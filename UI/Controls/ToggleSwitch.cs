using System;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using WpfBorder = System.Windows.Controls.Border;
using MediaBrush = System.Windows.Media.Brush;
using WpfControl = System.Windows.Controls.Control;

namespace FlowWheel.UI.Controls
{
    /// <summary>
    /// Lightweight toggle switch. The visual state (track color, thumb position) is driven
    /// entirely by the control template's IsOn trigger, so it follows the active theme
    /// automatically via DynamicResource brushes.
    /// </summary>
        [TemplatePart(Name = "PART_SwitchTrack", Type = typeof(WpfBorder))]
        [TemplatePart(Name = "PART_Thumb", Type = typeof(WpfBorder))]
        public class ToggleSwitch : WpfControl
        {
        static ToggleSwitch()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ToggleSwitch),
                new FrameworkPropertyMetadata(typeof(ToggleSwitch)));
        }

        public static readonly DependencyProperty IsOnProperty =
            DependencyProperty.Register(nameof(IsOn), typeof(bool), typeof(ToggleSwitch),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOnChanged));

        // Kept for API compatibility with older styles; the current template uses theme brushes.
        public static readonly DependencyProperty OnTextProperty =
            DependencyProperty.Register(nameof(OnText), typeof(string), typeof(ToggleSwitch),
                new PropertyMetadata("ON"));

        public static readonly DependencyProperty OffTextProperty =
            DependencyProperty.Register(nameof(OffText), typeof(string), typeof(ToggleSwitch),
                new PropertyMetadata("OFF"));

        public static readonly DependencyProperty OnColorProperty =
            DependencyProperty.Register(nameof(OnColor), typeof(MediaBrush), typeof(ToggleSwitch),
                new PropertyMetadata(null));

        public static readonly DependencyProperty OffColorProperty =
            DependencyProperty.Register(nameof(OffColor), typeof(MediaBrush), typeof(ToggleSwitch),
                new PropertyMetadata(null));

        public static readonly DependencyProperty ThumbColorProperty =
            DependencyProperty.Register(nameof(ThumbColor), typeof(MediaBrush), typeof(ToggleSwitch),
                new PropertyMetadata(null));

        public static readonly DependencyProperty RippleColorProperty =
            DependencyProperty.Register(nameof(RippleColor), typeof(MediaBrush), typeof(ToggleSwitch),
                new PropertyMetadata(null));

        public bool IsOn
        {
            get => (bool)GetValue(IsOnProperty);
            set => SetValue(IsOnProperty, value);
        }

        public string OnText
        {
            get => (string)GetValue(OnTextProperty);
            set => SetValue(OnTextProperty, value);
        }

        public string OffText
        {
            get => (string)GetValue(OffTextProperty);
            set => SetValue(OffTextProperty, value);
        }

        public MediaBrush OnColor
        {
            get => (MediaBrush)GetValue(OnColorProperty);
            set => SetValue(OnColorProperty, value);
        }

        public MediaBrush OffColor
        {
            get => (MediaBrush)GetValue(OffColorProperty);
            set => SetValue(OffColorProperty, value);
        }

        public MediaBrush ThumbColor
        {
            get => (MediaBrush)GetValue(ThumbColorProperty);
            set => SetValue(ThumbColorProperty, value);
        }

        public MediaBrush RippleColor
        {
            get => (MediaBrush)GetValue(RippleColorProperty);
            set => SetValue(RippleColorProperty, value);
        }

        public event RoutedPropertyChangedEventHandler<bool>? IsOnChanged;

        protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            IsOn = !IsOn;
            e.Handled = true;
        }

        protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Space || e.Key == System.Windows.Input.Key.Enter)
            {
                IsOn = !IsOn;
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new ToggleSwitchAutomationPeer(this);

        private static void OnIsOnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ToggleSwitch toggle)
            {
                toggle.IsOnChanged?.Invoke(toggle, new RoutedPropertyChangedEventArgs<bool>((bool)e.OldValue, (bool)e.NewValue));
                if (UIElementAutomationPeer.FromElement(toggle) is AutomationPeer peer)
                {
                    peer.RaisePropertyChangedEvent(
                        System.Windows.Automation.TogglePatternIdentifiers.ToggleStateProperty,
                        (bool)e.OldValue ? System.Windows.Automation.ToggleState.On : System.Windows.Automation.ToggleState.Off,
                        (bool)e.NewValue ? System.Windows.Automation.ToggleState.On : System.Windows.Automation.ToggleState.Off);
                }
            }
        }

        // The custom visual template otherwise exposes no automation control at all, so
        // screen readers and UI Automation cannot find or operate settings switches.
        private sealed class ToggleSwitchAutomationPeer : FrameworkElementAutomationPeer, System.Windows.Automation.Provider.IToggleProvider
        {
            private ToggleSwitch Toggle => (ToggleSwitch)Owner;

            public ToggleSwitchAutomationPeer(ToggleSwitch owner) : base(owner) { }

            protected override System.Windows.Automation.Peers.AutomationControlType GetAutomationControlTypeCore() =>
                System.Windows.Automation.Peers.AutomationControlType.CheckBox;

            protected override string GetClassNameCore() => nameof(ToggleSwitch);

            public override object? GetPattern(PatternInterface patternInterface) =>
                patternInterface == PatternInterface.Toggle ? this : base.GetPattern(patternInterface);

            System.Windows.Automation.ToggleState System.Windows.Automation.Provider.IToggleProvider.ToggleState =>
                Toggle.IsOn ? System.Windows.Automation.ToggleState.On : System.Windows.Automation.ToggleState.Off;

            void System.Windows.Automation.Provider.IToggleProvider.Toggle()
            {
                if (!Toggle.IsEnabled) return;
                Toggle.Dispatcher.Invoke(() => Toggle.IsOn = !Toggle.IsOn);
            }
        }
    }
}
