using System;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace FlowWheel.UI
{
    public partial class SplashWindow : Window
    {
        // 1 initial step (25%) + 3 SetStatus calls from App.OnStartup = 100%.
        private int _progressSteps = 1;
        private const int TotalSteps = 4;
        private bool _loadedAnimationsStarted;

        public SplashWindow()
        {
            InitializeComponent();

            var version = Assembly.GetExecutingAssembly().GetName().Version;
            if (version != null)
            {
                VersionText.Text = $"v{version.Major}.{version.Minor}.{version.Build}";
            }

            Loaded += OnLoaded;
            ApplyProgress(_progressSteps / (double)TotalSteps, animate: false);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_loadedAnimationsStarted) return;
            _loadedAnimationsStarted = true;

            if (!SystemParameters.ClientAreaAnimation)
            {
                RootGrid.Opacity = 1;
                IntroScale.ScaleX = IntroScale.ScaleY = 1;
                IntroShift.Y = 0;
                ApplyProgress(_progressSteps / (double)TotalSteps, animate: false);
                return;
            }

            // Soft entrance (opacity + slight scale + 8px rise). Short enough not to delay startup.
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            RootGrid.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = ease
            });
            var entrance = new DoubleAnimation(0.965, 1, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = ease
            };
            IntroScale.BeginAnimation(ScaleTransform.ScaleXProperty, entrance);
            IntroScale.BeginAnimation(ScaleTransform.ScaleYProperty, entrance);
            IntroShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(280))
            {
                EasingFunction = ease
            });

            StartMarkFloat();
            StartScrollCue();
        }

        private void StartMarkFloat()
        {
            // A barely-there 2.5px float gives the brand mark life without looking like a toy.
            var bob = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromSeconds(2.6),
                RepeatBehavior = RepeatBehavior.Forever
            };
            bob.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            bob.KeyFrames.Add(new EasingDoubleKeyFrame(-2.5, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.3)),
                new SineEase { EasingMode = EasingMode.EaseInOut }));
            bob.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.6)),
                new SineEase { EasingMode = EasingMode.EaseInOut }));
            MarkFloat.BeginAnimation(TranslateTransform.YProperty, bob);
        }

        private void StartScrollCue()
        {
            var paths = new[] { CueTop, CueMid, CueBottom };
            var shifts = new[] { CueTopShift, CueMidShift, CueBottomShift };
            for (int i = 0; i < paths.Length; i++)
            {
                TimeSpan begin = TimeSpan.FromMilliseconds(i * 150);
                var fade = new DoubleAnimationUsingKeyFrames
                {
                    Duration = TimeSpan.FromMilliseconds(1350),
                    BeginTime = begin,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.22, KeyTime.FromPercent(0)));
                fade.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromPercent(0.38), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
                fade.KeyFrames.Add(new EasingDoubleKeyFrame(0.22, KeyTime.FromPercent(0.78), new QuadraticEase { EasingMode = EasingMode.EaseIn }));
                fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.22, KeyTime.FromPercent(1.0)));
                paths[i].BeginAnimation(OpacityProperty, fade);

                var move = new DoubleAnimationUsingKeyFrames
                {
                    Duration = TimeSpan.FromMilliseconds(1350),
                    BeginTime = begin,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                move.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromPercent(0)));
                move.KeyFrames.Add(new EasingDoubleKeyFrame(2.4, KeyTime.FromPercent(0.38), new QuadraticEase { EasingMode = EasingMode.EaseOut }));
                move.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(0.78), new QuadraticEase { EasingMode = EasingMode.EaseIn }));
                shifts[i].BeginAnimation(TranslateTransform.YProperty, move);
            }
        }

        public void SetStatus(string text)
        {
            if (StatusText.Text != text)
            {
                StatusText.Text = text;
                if (SystemParameters.ClientAreaAnimation)
                {
                    // Brief fade/rise so status changes do not hard-swap.
                    var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
                    StatusText.BeginAnimation(OpacityProperty, new DoubleAnimation(0.3, 1, TimeSpan.FromMilliseconds(180))
                    {
                        EasingFunction = ease
                    });
                    StatusShift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(3, 0, TimeSpan.FromMilliseconds(180))
                    {
                        EasingFunction = ease
                    });
                }
            }
            _progressSteps++;
            ApplyProgress(_progressSteps / (double)TotalSteps, animate: true);
        }

        private void ApplyProgress(double ratio, bool animate)
        {
            if (ProgressFill == null || ProgressScale == null) return;
            ratio = Math.Clamp(ratio, 0, 1);
            ProgressScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            ProgressScale.ScaleX = animate ? ProgressScale.ScaleX : ratio;
            if (!animate || !SystemParameters.ClientAreaAnimation)
            {
                ProgressScale.ScaleX = ratio;
                return;
            }
            var anim = new DoubleAnimation
            {
                To = ratio,
                Duration = TimeSpan.FromMilliseconds(340),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            ProgressScale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        }

        /// <summary>
        /// Fades the splash out before closing so the hand-off does not feel abrupt.
        /// Falls back to an immediate close when animations are disabled or anything fails.
        /// </summary>
        public async Task CloseSmoothlyAsync()
        {
            if (!IsVisible || !SystemParameters.ClientAreaAnimation)
            {
                Close();
                return;
            }

            try
            {
                var done = new TaskCompletionSource<bool>();
                var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(110))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
                };
                fade.Completed += (_, _) => done.TrySetResult(true);
                RootGrid.BeginAnimation(OpacityProperty, fade);
                await Task.WhenAny(done.Task, Task.Delay(260));
            }
            catch
            {
                // Never let an exit animation block app startup.
            }
            Close();
        }
    }
}