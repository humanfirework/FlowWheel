using System.Reflection;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Media;

namespace FlowWheel.UI
{
    public partial class SplashWindow : Window
    {
        // 1 initial step (25%) + 3 SetStatus calls from App.OnStartup = 100%.
        private int _progressSteps = 1;
        private const int TotalSteps = 4;
        private const double ProgressBarWidth = 244;

        public SplashWindow()
        {
            InitializeComponent();

            var version = Assembly.GetExecutingAssembly().GetName().Version;
            if (version != null)
            {
                VersionText.Text = $"v{version.Major}.{version.Minor}.{version.Build}";
            }

            AnimateProgress();
        }

        public void SetStatus(string text)
        {
            StatusText.Text = text;
            _progressSteps++;
            AnimateProgress();
        }

        private void AnimateProgress()
        {
            if (ProgressFill == null) return;

            double ratio = System.Math.Min(1.0, _progressSteps / (double)TotalSteps);
            var scale = ProgressFill.RenderTransform as ScaleTransform ?? new ScaleTransform(0, 1);
            ProgressFill.RenderTransform = scale;
            ProgressFill.Width = ProgressBarWidth;
            var anim = new DoubleAnimation
            {
                To = ratio,
                Duration = System.TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            // Scaling keeps progress entirely on the render thread instead of relaying out a Border every frame.
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        }
    }
}
