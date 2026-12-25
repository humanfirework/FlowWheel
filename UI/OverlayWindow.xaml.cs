using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FlowWheel.Core;

using IOPath = System.IO.Path;
using WpfPoint = System.Windows.Point;
using WpfBrush = System.Windows.Media.Brush;
using WpfSize = System.Windows.Size;

namespace FlowWheel.UI
{
    public partial class OverlayWindow : Window
    {
        private int _currentIconSize = 48;
        private double _lastAnchorCenterX;
        private double _lastAnchorCenterY;
        private double _rotation;
        private double _rotationRate = 24;
        private bool _isSpinning;
        private bool _renderingSubscribed;
        private bool _breathingActive;
        private bool _readingMode;
        private double _guideX, _guideY;
        private DirectionVector _direction;
        private long _lastFrameTimestamp;
        private Storyboard? _breathingStoryboard;
        private readonly List<System.Windows.Shapes.Ellipse> _releaseRipples = new();

        // Damped-spring state (2nd order oscillator). Drives the visible push + elastic overshoot.
        private double _springX, _springY, _velX, _velY;
        private double _targetPushX, _targetPushY;
        private double _eyeX, _eyeY, _eyeVelX, _eyeVelY;
        private double _flapPhase;
        private double _maxTravel = 14;
        private double _chevronRadius = 40;
        private double _pullIntensity;

        // 8-way compass chevrons clockwise from North (N, NE, E, SE, S, SW, W, NW).
        private System.Windows.Shapes.Path[] _chevrons = Array.Empty<System.Windows.Shapes.Path>();
        private readonly double[] _chevronAngles = { 0, 45, 90, 135, 180, 225, 270, 315 };
        private readonly double[] _chevronGlow = new double[8];
        private readonly ScaleTransform[] _chevronScales = new ScaleTransform[8];
        private readonly RotateTransform[] _chevronRotates = new RotateTransform[8];
        private WpfBrush? _gemBrush;
        private WpfBrush? _gemBrightBrush;

        public OverlayWindow()
        {
            InitializeComponent();
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            // Avoid per-frame software effects; transforms run on the compositor.
            RenderOptions.SetEdgeMode(this, EdgeMode.Unspecified);
            _chevrons = new[] { ArrowUp, ArrowUpRight, ArrowRight, ArrowDownRight, ArrowDown, ArrowDownLeft, ArrowLeft, ArrowUpLeft };
            for (int i = 0; i < _chevrons.Length; i++)
            {
                _chevronRotates[i] = new RotateTransform(_chevronAngles[i]);
                _chevronScales[i] = new ScaleTransform(1, 1);
                _chevrons[i].RenderTransform = new TransformGroup { Children = { _chevronScales[i], _chevronRotates[i] } };
            }
            ApplyIconSize(ConfigManager.Current.IconSize);

            _breathingStoryboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };
            var fade = new DoubleAnimationUsingKeyFrames();
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(0.55, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(0.9, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.4)), new SineEase { EasingMode = EasingMode.EaseInOut }));
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(0.55, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.8)), new SineEase { EasingMode = EasingMode.EaseInOut }));
            Storyboard.SetTarget(fade, InnerRing);
            Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));
            _breathingStoryboard.Children.Add(fade);
        }

        public void LoadCustomIcon(string? customPath = null)
        {
            string? path = customPath ?? ConfigManager.Current.CustomIconPath;
            if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
            {
                CustomAnchorImage.Source = null;
                CustomIconLayer.Visibility = Visibility.Collapsed;
                GuideLayer.Visibility = Visibility.Visible;
                return;
            }

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                // Never lock a user-chosen image on disk.
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                CustomAnchorImage.Source = bitmap;
                CustomIconLayer.Visibility = Visibility.Visible;
                GuideLayer.Visibility = Visibility.Collapsed;
            }
            catch
            {
                CustomAnchorImage.Source = null;
                CustomIconLayer.Visibility = Visibility.Collapsed;
                GuideLayer.Visibility = Visibility.Visible;
            }
        }

        public void ApplyIconSize(int size)
        {
            _currentIconSize = Math.Clamp(size, 24, 96);
            Anchor.Width = Anchor.Height = _currentIconSize;
            double value = _currentIconSize;
            double center = value / 2;
            _maxTravel = value * 0.26;

            double outerD = value * 0.88, innerD = value * 0.70, glowD = value * 1.14;
            OuterRing.Width = OuterRing.Height = outerD;
            InnerRing.Width = InnerRing.Height = innerD;
            OuterGlow.Width = OuterGlow.Height = glowD;
            OuterRing.StrokeThickness = Math.Max(2.0, value / 24);
            InnerRing.StrokeThickness = Math.Max(1.0, value / 56);
            Canvas.SetLeft(OuterRing, center - outerD / 2);
            Canvas.SetTop(OuterRing, center - outerD / 2);
            Canvas.SetLeft(InnerRing, center - innerD / 2);
            Canvas.SetTop(InnerRing, center - innerD / 2);
            Canvas.SetLeft(OuterGlow, center - glowD / 2);
            Canvas.SetTop(OuterGlow, center - glowD / 2);
            RingOutline.Width = RingOutline.Height = outerD;
            Canvas.SetLeft(RingOutline, center - outerD / 2);
            Canvas.SetTop(RingOutline, center - outerD / 2);
            RingOutline.StrokeThickness = OuterRing.StrokeThickness + 2.6;
            WheelIndicator.Width = WheelIndicator.Height = value;
            Canvas.SetLeft(WheelIndicator, 0);
            Canvas.SetTop(WheelIndicator, 0);
            WheelRotate.CenterX = WheelRotate.CenterY = center;
            CompassFrame.Width = CompassFrame.Height = value;
            Canvas.SetLeft(CompassFrame, 0);
            Canvas.SetTop(CompassFrame, 0);
            CustomIconLayer.Width = CustomIconLayer.Height = value;
            Canvas.SetLeft(CustomIconLayer, 0);
            Canvas.SetTop(CustomIconLayer, 0);
            Eyes.Width = Eyes.Height = value;
            Canvas.SetLeft(Eyes, 0);
            Canvas.SetTop(Eyes, 0);

            double faceD = value * 0.68;
            GuideFaceFill.Width = GuideFaceFill.Height = faceD;
            Canvas.SetLeft(GuideFaceFill, center - faceD / 2);
            Canvas.SetTop(GuideFaceFill, center - faceD / 2);
            GuideFaceFill.StrokeThickness = Math.Max(1.3, value * 0.028);
            GuideLayer.Width = GuideLayer.Height = value;
            GuideOffset.X = _springX;
            GuideOffset.Y = _springY;
            CustomIconPush.X = _springX * 0.72;
            CustomIconPush.Y = _springY * 0.72;
            CustomAnchorImage.Width = CustomAnchorImage.Height = value * 0.84;
            Canvas.SetLeft(CustomAnchorImage, center - CustomAnchorImage.Width / 2);
            Canvas.SetTop(CustomAnchorImage, center - CustomAnchorImage.Height / 2);
            AnchorTilt.CenterX = AnchorTilt.CenterY = center;
            AnchorScale.CenterX = AnchorScale.CenterY = center;

            double eyeW = Math.Max(2.4, value * 0.088), eyeH = Math.Max(3, value * 0.128);
            double eyeY = center - value * 0.095;
            foreach (var eye in new[] { EyeLeft, EyeRight })
            {
                eye.Width = eyeW; eye.Height = eyeH;
            }
            Canvas.SetLeft(EyeLeft, center - value * 0.135 - eyeW / 2);
            Canvas.SetTop(EyeLeft, eyeY);
            Canvas.SetLeft(EyeRight, center + value * 0.135 - eyeW / 2);
            Canvas.SetTop(EyeRight, eyeY);
            EyesScale.CenterX = center; EyesScale.CenterY = center;
            foreach (var spark in new[] { EyeSparkLeft, EyeSparkRight })
            {
                spark.Width = Math.Max(0.9, eyeW * 0.36); spark.Height = Math.Max(1, eyeH * 0.28);
            }
            Canvas.SetLeft(EyeSparkLeft, center - value * 0.135 - eyeW / 2 + eyeW * 0.18);
            Canvas.SetTop(EyeSparkLeft, eyeY + eyeH * 0.16);
            Canvas.SetLeft(EyeSparkRight, center + value * 0.135 - eyeW / 2 + eyeW * 0.18);
            Canvas.SetTop(EyeSparkRight, eyeY + eyeH * 0.16);

            foreach (var blush in new[] { BlushLeft, BlushRight })
            {
                blush.Width = value * 0.105; blush.Height = value * 0.046;
            }
            Canvas.SetLeft(BlushLeft, center - value * 0.255);
            Canvas.SetTop(BlushLeft, center + value * 0.065);
            Canvas.SetLeft(BlushRight, center + value * 0.15);
            Canvas.SetTop(BlushRight, center + value * 0.065);

            double wingW = value * 0.31, wingH = value * 0.27;
            foreach (var wing in new[] { WingLeft, WingRight })
            {
                wing.Width = wingW; wing.Height = wingH;
            }
            Canvas.SetLeft(WingLeft, center - value * 0.52);
            Canvas.SetTop(WingLeft, center - value * 0.29);
            Canvas.SetLeft(WingRight, center + value * 0.21);
            Canvas.SetTop(WingRight, center - value * 0.29);

            Smile.Width = value * 0.18; Smile.Height = value * 0.09;
            Smile.StrokeThickness = Math.Max(1.4, value * 0.033);
            Canvas.SetLeft(Smile, center - Smile.Width / 2);
            Canvas.SetTop(Smile, center + value * 0.075);
            if (Smile.Data == null)
            {
                var figure = new PathFigure { StartPoint = new WpfPoint(0, 0) };
                figure.Segments.Add(new QuadraticBezierSegment(new WpfPoint(0.5, 1), new WpfPoint(1, 0), true));
                Smile.Data = new PathGeometry(new[] { figure });
            }
            ReadingIcon.Width = value * 0.30;
            ReadingIcon.Height = value * 0.30;
            Canvas.SetLeft(ReadingIcon, center - ReadingIcon.Width / 2);
            Canvas.SetTop(ReadingIcon, center - ReadingIcon.Height / 2);

            // Happy closed eyes (reading / release) + determined brows (dragging).
            HappyEyes.Width = HappyEyes.Height = value;
            Canvas.SetLeft(HappyEyes, 0);
            Canvas.SetTop(HappyEyes, 0);
            double happyW = Math.Max(5.2, value * 0.135), happyH = Math.Max(3.2, value * 0.084);
            HappyEyeLeft.Width = HappyEyeRight.Width = happyW;
            HappyEyeLeft.Height = HappyEyeRight.Height = happyH;
            double happyY = center - value * 0.095;
            Canvas.SetLeft(HappyEyeLeft, center - value * 0.135 - happyW / 2);
            Canvas.SetTop(HappyEyeLeft, happyY);
            Canvas.SetLeft(HappyEyeRight, center + value * 0.135 - happyW / 2);
            Canvas.SetTop(HappyEyeRight, happyY);

            Brows.Width = Brows.Height = value;
            Canvas.SetLeft(Brows, 0);
            Canvas.SetTop(Brows, 0);
            double browW = Math.Max(4.8, value * 0.13), browH = Math.Max(2.0, value * 0.052);
            BrowLeft.Width = BrowRight.Width = browW;
            BrowLeft.Height = BrowRight.Height = browH;
            double browY = center - value * 0.225;
            Canvas.SetLeft(BrowLeft, center - value * 0.14 - browW / 2);
            Canvas.SetTop(BrowLeft, browY);
            Canvas.SetLeft(BrowRight, center + value * 0.14 - browW / 2);
            Canvas.SetTop(BrowRight, browY);

            MouthO.Width = value * 0.086;
            MouthO.Height = value * 0.105;
            Canvas.SetLeft(MouthO, center - MouthO.Width / 2);
            Canvas.SetTop(MouthO, center + value * 0.072);

            // Position 8 directional chevrons radially outside the compass bezel.
            double chevronRadius = value * 0.72;
            _chevronRadius = chevronRadius;
            for (int i = 0; i < _chevrons.Length; i++)
            {
                var chevron = _chevrons[i];
                chevron.Width = value * 0.17;
                chevron.Height = value * 0.17;
                double rad = _chevronAngles[i] * Math.PI / 180.0;
                Canvas.SetLeft(chevron, center + chevronRadius * Math.Sin(rad) - chevron.Width / 2);
                Canvas.SetTop(chevron, center - chevronRadius * Math.Cos(rad) - chevron.Height / 2);
                _chevronRotates[i].Angle = _chevronAngles[i];
            }

            StaticGeometry(TrackLong, center, value * 0.41, value * 0.055);
            StaticGeometry(TrackShort, center, value * 0.33, value * 0.03);

            Canvas.SetLeft(ReadingSpeedText, center - value * 0.42);
            Canvas.SetTop(ReadingSpeedText, center + value * 0.58);
            Canvas.SetLeft(BreakSpeedIndicator, center + value * 0.38);
            Canvas.SetTop(BreakSpeedIndicator, center - value * 0.78);

            // Floating state badge sits between the top and right gem arrows (never covers them).
            double badgeScale = Math.Max(0.62, value * 0.44 / 24.0);
            BadgeScale.ScaleX = BadgeScale.ScaleY = badgeScale;
            Canvas.SetLeft(StateBadge, center + value * 0.60);
            Canvas.SetTop(StateBadge, center - value * 0.66);
        }

        private static void StaticGeometry(System.Windows.Shapes.Path path, double center, double radius, double tickLen)
        {
            var geometry = new PathGeometry();
            foreach (var angle in new[] { 0.0, 45, 90, 135, 180, 225, 270, 315 })
            {
                double a = angle * Math.PI / 180.0;
                double sin = Math.Sin(a), cos = Math.Cos(a);
                var fig = new PathFigure { StartPoint = new WpfPoint(center + radius * sin, center - radius * cos) };
                fig.Segments.Add(new LineSegment(new WpfPoint((radius - tickLen) * sin + center, center - (radius - tickLen) * cos), true));
                geometry.Figures.Add(fig);
            }
            geometry.Freeze();
            path.Data = geometry;
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_TOOLWINDOW);
        }

        private DateTime _motionStart;
        private double _motionFromScale, _motionToScale = 1;
        private double _motionGlowFrom, _motionGlowTo = 1;
        private bool _motionRendered = true;

        private void OnCompositionRendering(object? sender, EventArgs e)
        {
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            // Performance mode caps overlay animation fps (Balanced 60, Power Saver 30,
            // High Performance follows the monitor). Skipping early frames before dt is
            // updated keeps the spring simulation time-correct.
            int fpsCap = PerformanceTuning.GetOverlayFpsCap(ConfigManager.Current.PerformanceMode);
            if (fpsCap > 0 && _lastFrameTimestamp != 0
                && now - _lastFrameTimestamp < (long)(System.Diagnostics.Stopwatch.Frequency / fpsCap * 0.9))
                return;
            double dt = _lastFrameTimestamp == 0 ? 1.0 / 120.0 : (double)(now - _lastFrameTimestamp) / System.Diagnostics.Stopwatch.Frequency;
            _lastFrameTimestamp = now;
            dt = Math.Clamp(dt, 0.0, 0.05);
            _clockSeconds += dt;

            // Second-order damped spring: m*x'' + c*x' + k*(x - target) = 0
            // w = omega (rad/s), z = damping ratio. z < 1 gives a lively overshoot ("往上推就弹上去").
            StepSpring(ref _springX, ref _velX, _targetPushX, 36.0, 0.46, dt);
            StepSpring(ref _springY, ref _velY, _targetPushY, 36.0, 0.46, dt);

            double scale = _motionRendered ? _motionToScale : InterpolateScale(dt);
            AnchorScale.ScaleX = AnchorScale.ScaleY = scale;
            double glow = _motionGlowFrom + (_motionGlowTo - _motionGlowFrom) * (_motionRendered ? 1 : Math.Clamp((DateTime.UtcNow - _motionStart).TotalMilliseconds / 140.0, 0, 1));
            GlowScale.ScaleX = GlowScale.ScaleY = glow;

            // Push body along pull direction. Compass stays fixed, character flies inside/through it.
            _guideX = _springX;
            _guideY = _springY;
            GuideOffset.X = _springX;
            GuideOffset.Y = _springY;
            CustomIconPush.X = _springX * 0.72;
            CustomIconPush.Y = _springY * 0.72;

            // Volume-preserving directional squash & stretch aligned to velocity (or displacement).
            double speed = Math.Sqrt(_velX * _velX + _velY * _velY);
            double disp = Math.Sqrt(_springX * _springX + _springY * _springY);
            double ux = 0, uy = 1;
            if (speed > 30) { ux = _velX / speed; uy = _velY / speed; }
            else if (disp > 0.4) { ux = _springX / disp; uy = _springY / disp; }
            double along = 1.0 + Math.Clamp(speed / 1600.0, 0, 0.22) + Math.Clamp(disp / Math.Max(1, _maxTravel), 0, 1) * 0.08;
            double perp = 1.0 / Math.Sqrt(along);
            double cx = _currentIconSize / 2.0, cy = _currentIconSize / 2.0;
            double m00 = perp + (along - perp) * ux * ux;
            double m01 = (along - perp) * ux * uy;
            double m11 = perp + (along - perp) * uy * uy;
            // Apply volume-preserving directional stretch around body center.
            var mat = new Matrix(m00, m01, m01, m11, cx - (m00 * cx + m01 * cy), cy - (m01 * cx + m11 * cy));
            GuideDeform.Matrix = mat;

            AnchorTilt.Angle = Math.Clamp(_springX / Math.Max(1, _maxTravel) * 8.0, -11, 11);

            // Eyes lead the body toward the pull direction; add velocity lookahead.
            double eyeLeadX = _direction.X * _currentIconSize * 0.042 * Math.Max(0.35, _pullIntensity) + _velX * 0.006;
            double eyeLeadY = _direction.Y * _currentIconSize * 0.030 * Math.Max(0.35, _pullIntensity) + _velY * 0.006;
            StepSpring(ref _eyeX, ref _eyeVelX, eyeLeadX, 56.0, 0.62, dt);
            StepSpring(ref _eyeY, ref _eyeVelY, eyeLeadY, 56.0, 0.62, dt);
            EyesOffset.X = _eyeX;
            EyesOffset.Y = _eyeY;

            bool active = _direction.Magnitude > 0.01 || disp > 0.4 || speed > 15;
            double phase = _clockSeconds % 3.8;
            double blink = !active && phase is > 3.45 and < 3.72 ? Math.Sin((phase - 3.45) / 0.27 * Math.PI) : 0;
            EyesScale.ScaleX = 1 + (active ? 0.08 : 0);
            EyesScale.ScaleY = (active ? 1.10 : 1) * (1 - 0.88 * blink);

            bool delighted = _delightUntil > DateTime.UtcNow;
            Smile.Opacity = delighted || _pullIntensity > 0.55 ? 1 : 0.72;
            ApplyExpression(active, delighted);

            // Wing secondary follow-through: integrate phase so flutter speed changes never pop.
            double flapFreq = 8.0 + _pullIntensity * 34.0;
            _flapPhase += dt * flapFreq;
            double flapAmp = 4.0 + _pullIntensity * 15.0;
            double lift = 12 + _pullIntensity * 8 + Math.Sin(_flapPhase) * flapAmp + _velY * 0.007 - _velX * 0.002;
            WingLeftTilt.Angle = lift;
            WingRightTilt.Angle = -lift;

            // Compass rotation reflects horizontal pull and spin, calmer when idle.
            if (_isSpinning && !_readingMode)
            {
                double targetRate = Math.Abs(_direction.X) > 0.05 ? _direction.X * 150 : 18;
                _rotationRate += (targetRate - _rotationRate) * Math.Min(1, dt * 8);
                _rotation = (_rotation + _rotationRate * dt) % 360;
            }
            WheelRotate.Angle = _rotation;

            UpdateChevronCompass(dt, cx, _chevronRadius);
            UpdateStateBadge(active, dt);
        }

        /// <summary>
        /// Cursor-pack style expressions: normal open eyes at rest, determined brows while
        /// pulling, happy closed arches when reading or celebrating a release.
        /// </summary>
        private void ApplyExpression(bool active, bool delighted)
        {
            bool happy = delighted || _readingMode;
            HappyEyes.Visibility = happy ? Visibility.Visible : Visibility.Collapsed;
            Eyes.Visibility = happy ? Visibility.Collapsed : Visibility.Visible;
            Brows.Opacity = (!happy && active) ? Math.Clamp(0.35 + _pullIntensity * 0.75, 0.35, 1.0) : 0.0;
            MouthO.Visibility = delighted ? Visibility.Visible : Visibility.Collapsed;
            Smile.Visibility = delighted ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// Floating corner badge that mirrors the active mode, like the glyph paired with each
        /// character pose in an anime cursor skin (pointer / move / book / bolt).
        /// </summary>
        private void UpdateStateBadge(bool active, double dt)
        {
            bool reading = _readingMode;
            bool move = !reading && active;
            bool bolt = !reading && !move && ConfigManager.Current.BreakSpeedLimit;
            BadgePointer.Visibility = (!reading && !move && !bolt) ? Visibility.Visible : Visibility.Collapsed;
            BadgeMove.Visibility = move ? Visibility.Visible : Visibility.Collapsed;
            BadgeBook.Visibility = reading ? Visibility.Visible : Visibility.Collapsed;
            BadgeBolt.Visibility = bolt ? Visibility.Visible : Visibility.Collapsed;

            // Gentle float; the badge counter-moves a little against the body push.
            double bob = Math.Sin(_clockSeconds * 4.2) * 0.9;
            BadgeOffset.X = -_springX * 0.18;
            BadgeOffset.Y = -_springY * 0.18 + bob;
        }

        private double _clockSeconds;
        private DateTime _delightUntil;
        private void UpdateChevronCompass(double dt, double center, double chevronRadius)
        {
            double pull = _direction.Magnitude > 0.01 && !_readingMode ? Math.Clamp(0.45 + _direction.Magnitude / 80.0, 0.45, 1) : 0;
            double smooth = 1 - Math.Exp(-dt * 28);
            for (int i = 0; i < _chevrons.Length; i++)
            {
                double rad = _chevronAngles[i] * Math.PI / 180.0;
                double sx = Math.Sin(rad), sy = -Math.Cos(rad);
                double dot = pull > 0.005 ? _direction.X * sx + _direction.Y * sy : 0;
                double target = Math.Pow(Math.Max(0, dot), 5.0) * pull;
                _chevronGlow[i] += (target - _chevronGlow[i]) * smooth;
                double g = _chevronGlow[i];
                var c = _chevrons[i];
                c.Visibility = Visibility.Visible;
                c.Opacity = 0.5 + 0.5 * g;
                double pushR = chevronRadius + g * 3.6;
                Canvas.SetLeft(c, center + pushR * sx - c.Width / 2);
                Canvas.SetTop(c, center + pushR * sy - c.Height / 2);

                // Active arrow pops outward with the mint-bright gem fill, like a pressed cursor glyph.
                var scale = _chevronScales[i];
                scale.ScaleX = scale.ScaleY = 0.9 + 0.36 * g;
                if (_gemBrush != null && _gemBrightBrush != null)
                    c.Fill = g > 0.45 ? _gemBrightBrush : _gemBrush;
            }
        }

        private static void StepSpring(ref double x, ref double v, double target, double omega, double zeta, double dt)
        {
            // Semi-implicit Euler with substeps stays stable at high refresh rates and fast mouse moves.
            const int substeps = 4;
            double h = dt / substeps;
            double w2 = omega * omega, damping = 2 * zeta * omega;
            for (int i = 0; i < substeps; i++)
            {
                double acc = w2 * (target - x) - damping * v;
                v += acc * h;
                x += v * h;
            }
            if (Math.Abs(target - x) < 0.01 && Math.Abs(v) < 0.05)
            {
                x = target;
                v = 0;
            }
        }

        private double InterpolateScale(double dt)
        {
            _motionFromScale += (_motionToScale - _motionFromScale) * Math.Min(1, dt * 18);
            if (Math.Abs(_motionToScale - _motionFromScale) < 0.002)
            {
                _motionFromScale = _motionToScale;
                _motionRendered = true;
            }
            return _motionFromScale;
        }

        private void SubscribeRendering()
        {
            if (_renderingSubscribed) return;
            _renderingSubscribed = true;
            _lastFrameTimestamp = 0;
            CompositionTarget.Rendering += OnCompositionRendering;
        }

        private void UpdateRenderingDemand()
        {
            bool demand = IsVisible && Anchor.Visibility == Visibility.Visible && _isSpinning;
            if (demand) SubscribeRendering();
            else if (_renderingSubscribed)
            {
                CompositionTarget.Rendering -= OnCompositionRendering;
                _renderingSubscribed = false;
            }
        }

        public void ShowAnchor(double x, double y)
        {
            ApplyIconSize(ConfigManager.Current.IconSize);
            LoadCustomIcon();
            // Resources swap when the user switches light/dark theme; re-resolve them on every
            // show so a previously created overlay does not keep the old palette.
            ApplyGuideColors();
            _lastAnchorCenterX = x;
            _lastAnchorCenterY = y;
            _clockSeconds = 0;
            _direction = default;
            _targetPushX = _targetPushY = 0;
            _springX = _springY = _velX = _velY = 0;
            _eyeX = _eyeY = _eyeVelX = _eyeVelY = 0;
            _pullIntensity = 0;
            _guideX = _guideY = 0;
            GuideOffset.X = GuideOffset.Y = 0;
            CustomIconPush.X = CustomIconPush.Y = 0;
            GuideDeform.Matrix = Matrix.Identity;
            AnchorTilt.Angle = 0;
            EyesOffset.X = EyesOffset.Y = 0;
            EyesScale.ScaleX = EyesScale.ScaleY = 1;
            for (int i = 0; i < _chevronGlow.Length; i++) _chevronGlow[i] = 0;
            Array.Clear(_chevronGlow, 0, _chevronGlow.Length);

            _motionFromScale = _motionToScale = 1;
            AnchorScale.ScaleX = AnchorScale.ScaleY = 1;
            _motionGlowFrom = _motionGlowTo = 0.55;
            GlowScale.ScaleX = GlowScale.ScaleY = 0.55;
            WheelIndicator.Opacity = 1;
            _motionRendered = true;
            _delightUntil = default;
            Smile.Visibility = Visibility.Visible;
            Eyes.Visibility = Visibility.Visible;
            HappyEyes.Visibility = Visibility.Collapsed;
            Brows.Opacity = 0;
            MouthO.Visibility = Visibility.Collapsed;
            Eyes.Opacity = 1;
            Anchor.Opacity = 1;
            Canvas.SetLeft(Anchor, x - Anchor.Width / 2);
            Canvas.SetTop(Anchor, y - Anchor.Height / 2);
            Anchor.Visibility = Visibility.Visible;
            ReadingSpeedText.Visibility = _readingMode ? Visibility.Visible : Visibility.Collapsed;
            SetBreakSpeedIndicator(ConfigManager.Current.BreakSpeedLimit);
            Wings.Visibility = _readingMode ? Visibility.Collapsed : Visibility.Visible;
            ReadingIcon.Visibility = Visibility.Collapsed;
            if (!_readingMode) WheelIndicator.Visibility = Visibility.Visible;
            _rotation = 0;
            _rotationRate = 24;
            _isSpinning = true;
            this.Show();
            SetBreathingActive(true);
            Anchor.BeginAnimation(OpacityProperty, null);
            Anchor.Opacity = 1;
            UpdateRenderingDemand();
            if (SystemParameters.ClientAreaAnimation)
            {
                // Pop in with a soft elastic scale, never slide from screen origin.
                Anchor.BeginAnimation(OpacityProperty, new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(140))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                });
                var pop = new DoubleAnimation(0.7, 1.0, TimeSpan.FromMilliseconds(260))
                {
                    EasingFunction = new BackEase { Amplitude = 0.45, EasingMode = EasingMode.EaseOut }
                };
                AnchorScale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
                AnchorScale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
            }
        }

        public void PlayReleaseRipple(DirectionVector direction)
        {
            _delightUntil = DateTime.UtcNow.AddMilliseconds(320);
            var accent = TryFindResource("Brush.Overlay.Glow") as WpfBrush;
            var ripple = new System.Windows.Shapes.Ellipse
            {
                Width = _currentIconSize * 0.9, Height = _currentIconSize * 0.9,
                Stroke = accent ?? System.Windows.Media.Brushes.DodgerBlue, StrokeThickness = 2.0, Opacity = 0.55,
                RenderTransformOrigin = new WpfPoint(0.5, 0.5),
                RenderTransform = new ScaleTransform(0.7, 0.7)
            };
            double kick = Math.Min(26, direction.Magnitude * 0.16);
            Canvas.SetLeft(ripple, _lastAnchorCenterX + direction.X * kick - ripple.Width / 2);
            Canvas.SetTop(ripple, _lastAnchorCenterY + direction.Y * kick - ripple.Height / 2);
            MainCanvas.Children.Add(ripple);
            _releaseRipples.Add(ripple);
            var growX = new DoubleAnimation(0.7, 1.85, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var growY = new DoubleAnimation(0.7, 1.85, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var fade = new DoubleAnimation(0.55, 0, TimeSpan.FromMilliseconds(280)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            if (ripple.RenderTransform is ScaleTransform scale)
            {
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, growX);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, growY);
            }
            fade.Completed += (s, e) =>
            {
                MainCanvas.Children.Remove(ripple);
                _releaseRipples.Remove(ripple);
            };
            ripple.BeginAnimation(OpacityProperty, fade);
        }

        public void SetReadingMode(bool enabled)
        {
            _readingMode = enabled;
            // The floating corner badge already shows the book glyph; keep the face clear so
            // the happy closed-eye expression stays visible while reading.
            ReadingIcon.Visibility = Visibility.Collapsed;
            Wings.Visibility = enabled ? Visibility.Collapsed : Visibility.Visible;
            ReadingSpeedText.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            if (enabled) UpdateDirection(default);
        }

        public void UpdateReadingSpeed(double speed)
        {
            if (ReadingSpeedText.Child is TextBlock tb) tb.Text = $"{(int)speed} px/s";
        }

        public void SetBreakSpeedIndicator(bool enabled)
        {
            BreakSpeedIndicator.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            if (enabled && SystemParameters.ClientAreaAnimation)
            {
                var pulse = new DoubleAnimationUsingKeyFrames
                {
                    RepeatBehavior = RepeatBehavior.Forever,
                    Duration = TimeSpan.FromSeconds(2)
                };
                pulse.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                pulse.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.08, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.45))));
                pulse.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1))));
                BreakSpeedScale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
                BreakSpeedScale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
            }
            else
            {
                BreakSpeedScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                BreakSpeedScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            }
        }

        public void UpdateDirection(bool up, bool down, bool left, bool right) =>
            UpdateDirection(new DirectionVector((right ? 1 : 0) - (left ? 1 : 0), (down ? 1 : 0) - (up ? 1 : 0), 1));

        public void UpdateDirection(DirectionVector direction)
        {
            _direction = direction;
            SetBreathingActive(direction.Magnitude <= 0.1 && !_isSpinning);
            if (direction.Magnitude > 0.01)
            {
                // Distance 0 -> 100px maps to full deflection; deadzone filtering happens in AutoScrollManager.
                double pull = Math.Clamp(0.25 + direction.Magnitude / 110.0, 0.25, 1.0);
                _pullIntensity = pull;
                _targetPushX = direction.X * _maxTravel * pull;
                _targetPushY = direction.Y * _maxTravel * pull;
                _motionGlowTo = 0.55 + 0.35 * pull;
            }
            else
            {
                _pullIntensity = 0;
                _targetPushX = 0;
                _targetPushY = 0;
                _motionGlowTo = 0.5;
            }
            _motionGlowFrom = GlowScale.ScaleX;
            _motionStart = DateTime.UtcNow;
        }

        private void ApplyGuideColors()
        {
            var ink = (WpfBrush)FindResource("Brush.Overlay.Ink");
            var gem = (WpfBrush)FindResource("Brush.Overlay.Gem");
            _gemBrush = gem;
            _gemBrightBrush = (WpfBrush)FindResource("Brush.Overlay.Gem.Bright");
            OuterRing.Stroke = (WpfBrush)FindResource("Brush.Overlay.Ring");
            RingOutline.Stroke = (WpfBrush)FindResource("Brush.Overlay.RingShade");
            InnerRing.Stroke = (WpfBrush)FindResource("Brush.Overlay.Edge");
            GuideFaceFill.Stroke = (WpfBrush)FindResource("Brush.Overlay.Edge");
            EyeLeft.Fill = EyeRight.Fill = ink;
            EyeSparkLeft.Fill = EyeSparkRight.Fill = (WpfBrush)FindResource("Brush.Overlay.Face");
            Smile.Stroke = ink;
            MouthO.Fill = ink;
            HappyEyeLeft.Stroke = HappyEyeRight.Stroke = ink;
            BrowLeft.Stroke = BrowRight.Stroke = ink;
            WingLeft.Fill = WingRight.Fill = (WpfBrush)FindResource("Brush.Overlay.Wing");
            BlushLeft.Fill = BlushRight.Fill = (WpfBrush)FindResource("Brush.Action");
            TrackLong.Stroke = TrackShort.Stroke = (WpfBrush)FindResource("Brush.Overlay.Edge");
            ReadingIcon.Fill = ink;
            foreach (var c in _chevrons)
            {
                c.Fill = gem;
                c.Stroke = ink;
            }
            StateBadgeBg.Background = (WpfBrush)FindResource("Brush.Overlay.Face");
            StateBadgeBg.BorderBrush = ink;
            BadgePointer.Fill = BadgeMove.Fill = BadgeBook.Fill = BadgeBolt.Fill = gem;
            BadgePointer.Stroke = BadgeMove.Stroke = BadgeBook.Stroke = BadgeBolt.Stroke = ink;
        }

        protected override void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
            ApplyGuideColors();
        }

        private void SetBreathingActive(bool active)
        {
            if (_breathingActive == active) return;
            _breathingActive = active;
            if (active && SystemParameters.ClientAreaAnimation && IsVisible)
            {
                _breathingStoryboard?.Begin(this, true);
            }
            else
            {
                _breathingStoryboard?.Stop(this);
                InnerRing.Opacity = 0.45;
            }
        }

        public void UpdateDistance(double distance)
        {
            double opacity = distance < 60 ? 0.35 + distance / 60 * 0.65 : distance > 180 ? Math.Max(0.35, 1 - (distance - 180) / 450) : 1;
            GuideLayer.Opacity = opacity;
            CustomAnchorImage.Opacity = opacity;
        }

        public void HideAnchor()
        {
            _isSpinning = false;
            _motionRendered = true;
            SetBreakSpeedIndicator(false);
            if (_releaseRipples.Count > 0)
            {
                foreach (var ripple in _releaseRipples) MainCanvas.Children.Remove(ripple);
                _releaseRipples.Clear();
            }
            // Unsubscribe immediately so a hidden pet never burns CPU/GPU cycles.
            if (_renderingSubscribed)
            {
                CompositionTarget.Rendering -= OnCompositionRendering;
                _renderingSubscribed = false;
            }
            SetBreathingActive(false);
            _springX = _springY = _velX = _velY = 0;
            _targetPushX = _targetPushY = 0;
            GuideOffset.X = GuideOffset.Y = 0;

            if (!SystemParameters.ClientAreaAnimation || !IsVisible)
            {
                Anchor.Visibility = Visibility.Collapsed;
                Hide();
                return;
            }
            var curtain = new DoubleAnimation(Anchor.Opacity, 0, TimeSpan.FromMilliseconds(100)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            curtain.Completed += (s, e) =>
            {
                if (_isSpinning) return;
                Anchor.BeginAnimation(OpacityProperty, null);
                Anchor.Visibility = Visibility.Collapsed;
                Hide();
            };
            Anchor.BeginAnimation(OpacityProperty, curtain);
        }
    }
}
