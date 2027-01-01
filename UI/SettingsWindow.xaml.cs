using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using FlowWheel.Core;
using FlowWheel.UI.Controls;
using MediaColor = System.Windows.Media.Color;
using WpfApplication = System.Windows.Application;
using WpfMessageBox = System.Windows.MessageBox;
using Button = System.Windows.Controls.Button;
using RadioButton = System.Windows.Controls.RadioButton;
using ToggleButton = System.Windows.Controls.Primitives.ToggleButton;
using Brush = System.Windows.Media.Brush;
using Point = System.Windows.Point;

namespace FlowWheel.UI
{
    public partial class SettingsWindow : Wpf.Ui.Controls.FluentWindow
    {
        private readonly ScrollEngine _engine;
        private readonly AutoScrollManager _manager;
        private readonly MouseHook? _mouseHook;
        private readonly KeyboardHook? _keyboardHook;
        private WindowManager _windowManager;
        private bool _allowClose;
        private bool _isDarkMode = false;
        private string _currentPage = "General";
        private bool _isListening = false;
        private bool _isReadingModeListening = false;
        private bool _isToggleHotkeyListening = false;
        private string _previousTriggerKey = "";
        private string _previousReadingModeHotkey = "";
        private string _previousToggleHotkey = "";
        private bool _isUpdatingHotkeyInput = false;
        private bool _isApplyingSystemTheme = false;
        private bool _isInitializing = true;

        /// <summary>
        /// One row of the sidebar registry. Adding a new settings page = add one entry in
        /// BuildNavRegistry() + one panel in XAML; navigation, indicator animation, page order
        /// and headers all read from this list instead of six hard-coded arrays.
        /// </summary>
        private sealed class NavEntry
        {
            public string Key = "";
            public RadioButton Button = null!;
            public StackPanel Page = null!;
            public ToggleButton? Group;
        }

        private readonly List<NavEntry> _navEntries = new();
        private bool _navRegistryReady;

        public SettingsWindow(ScrollEngine engine, AutoScrollManager manager, WindowManager windowManager, MouseHook? mouseHook = null, KeyboardHook? keyboardHook = null)
        {
            UiResources.EnsureLoaded(ConfigManager.Current.IsDarkMode);
            InitializeComponent();
            _engine = engine;
            _manager = manager;
            _windowManager = windowManager;
            _mouseHook = mouseHook;
            _keyboardHook = keyboardHook;

            var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            if (version != null)
            {
                string betaSuffix = GetBetaSuffix();
                VersionText.Text = $"Version {version.Major}.{version.Minor}.{version.Build}{betaSuffix}";
                VersionLabel.Text = $"v{version.Major}.{version.Minor}.{version.Build}{betaSuffix}";
            }

            InitializeValues();
            UpdateLocalizedTexts();
            _isInitializing = false;
            ApplySavedWindowPlacement();
            SetupNavigation();
            SetupDarkMode();
            SetupWindowAnimations();
            Loaded += (_, _) =>
            {
                MoveNavigationIndicator(false);
                // WPF focuses the first focusable control (the active nav item) on activation,
                // which paints a bright keyboard-focus ring on a fresh mouse-opened window.
                // Move focus off it until the user actually tabs; keyboard navigation still
                // shows the same visible focus style.
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        System.Windows.Input.Keyboard.ClearFocus();
                        System.Windows.Input.FocusManager.SetFocusedElement(this, null);
                    }
                    catch { }
                }), DispatcherPriority.Input);
            };
            PreviewKeyDown += OnWindowPreviewKeyDown;
            CheckUpdateOnStartup();
        }

        /// <summary>Esc hides the settings window to the tray (unless a hotkey is being captured).</summary>
        private void OnWindowPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key != System.Windows.Input.Key.Escape) return;
            if (_isListening || _isReadingModeListening || _isToggleHotkeyListening) return;
            Hide();
            e.Handled = true;
        }

        /// <summary>
        /// Soft fade-in every time the window becomes visible.
        /// </summary>
        private void SetupWindowAnimations()
        {
            // Animate the root content, NOT Window.Opacity: setting layered-window opacity
            // below 1 switches WPF off the normal composition path and causes Mica flicker.
            RootContentGrid.Opacity = 0;
            IsVisibleChanged += (s, e) =>
            {
                if (e.NewValue is bool visible && visible)
                {
                    var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180))
                    {
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    RootContentGrid.BeginAnimation(OpacityProperty, fadeIn);
                }
            };
        }

        private void InitializeValues()
        {
            ApplyConfigToControls();
            // Populate every control before subscribing: startup is not a user edit.
            SetupEventHandlers();
        }

        /// <summary>Rebuilds all control values from ConfigManager.Current without re-subscribing events.</summary>
        private void ApplyConfigToControls()
        {
            SpeedSlider.Value = ConfigManager.Current.Sensitivity;
            DeadzoneSlider.Value = ConfigManager.Current.Deadzone;
            IndependentDeadzoneToggle.IsOn = ConfigManager.Current.UseIndependentDeadzone;
            VerticalDeadzoneSlider.Value = ConfigManager.Current.DeadzoneVertical;
            HorizontalDeadzoneSlider.Value = ConfigManager.Current.DeadzoneHorizontal;
            UpdateDeadzonePanelVisibility();
            
            // 独立灵敏度设置
            IndependentSensitivityToggle.IsOn = ConfigManager.Current.UseIndependentSensitivity;
            VerticalSpeedSlider.Value = ConfigManager.Current.SensitivityVertical;
            HorizontalSpeedSlider.Value = ConfigManager.Current.SensitivityHorizontal;
            UpdateSensitivityPanelVisibility();
            
            // 阅读模式设置
            ReadingSpeedSlider.Value = ConfigManager.Current.ReadingModeSpeed;
            ReadingMaxSpeedSlider.Value = ConfigManager.Current.ReadingModeMaxSpeed;
            ReadingStepSlider.Value = ConfigManager.Current.ReadingModeSpeedStep;

            // 方向反转
            InvertVerticalToggle.IsOn = ConfigManager.Current.InvertVerticalScroll;
            InvertHorizontalToggle.IsOn = ConfigManager.Current.InvertHorizontalScroll;

            // 平滑滚轮设置
            SmoothWheelToggle.IsOn = ConfigManager.Current.SmoothWheelEnabled;
            SmoothWheelSlider.Value = ConfigManager.Current.SmoothWheelDuration;
            SmoothWheelPanel.Visibility = ConfigManager.Current.SmoothWheelEnabled
                ? Visibility.Visible : Visibility.Collapsed;

            // 跟随系统主题
            FollowSystemToggle.IsOn = ConfigManager.Current.FollowSystemTheme;

            // 加速度曲线设置
            foreach (ComboBoxItem item in AccelerationCurveCombo.Items)
            {
                if (item.Tag?.ToString() == ConfigManager.Current.AccelerationCurve.ToString())
                {
                    item.IsSelected = true;
                    break;
                }
            }
            ExponentSlider.Value = ConfigManager.Current.AccelerationExponent;
            LogBaseSlider.Value = ConfigManager.Current.AccelerationLogBase;
            SigmoidMidpointSlider.Value = ConfigManager.Current.SigmoidMidpoint;
            SigmoidSteepnessSlider.Value = ConfigManager.Current.SigmoidSteepness;
            
            if (CurveEditorControl != null)
            {
                CurveEditorControl.CurvePoints = new List<CustomCurvePoint>(ConfigManager.Current.CustomCurvePoints);
                CurveEditorControl.CurveType = ConfigManager.Current.AccelerationCurve;
                CurveEditorControl.Config = ConfigManager.Current;
            }

            if (CurvePreviewControl != null)
            {
                CurvePreviewControl.CurveType = ConfigManager.Current.AccelerationCurve;
                CurvePreviewControl.Exponent = ConfigManager.Current.AccelerationExponent;
                CurvePreviewControl.LogBase = ConfigManager.Current.AccelerationLogBase;
                CurvePreviewControl.SigmoidMidpoint = ConfigManager.Current.SigmoidMidpoint;
                CurvePreviewControl.SigmoidSteepness = ConfigManager.Current.SigmoidSteepness;
                CurvePreviewControl.CustomPoints = ConfigManager.Current.CustomCurvePoints;
            }

            // 高级参数设置
            AdvancedSettingsToggle.IsOn = ConfigManager.Current.ShowAdvancedSettings;
            FrictionSlider.Value = ConfigManager.Current.Friction;
            InertiaSlider.Value = ConfigManager.Current.InertiaMultiplier;
            ResponseTimeSlider.Value = ConfigManager.Current.ResponseTime * 1000;
            AxisLockSlider.Value = ConfigManager.Current.AxisLockRatio;
            SoftStartSlider.Value = ConfigManager.Current.SoftStartRange;
            // Set Maximum BEFORE Value: with BreakSpeedLimit on, the configured speed may be
            // above the XAML default maximum (3000); assigning Value first would silently clamp it.
            BreakSpeedLimitToggle.IsOn = ConfigManager.Current.BreakSpeedLimit;
            if (BreakSpeedLimitToggle.IsOn)
            {
                BreakSpeedLimitPanel.Visibility = Visibility.Visible;
                MaxScrollSpeedSlider.Maximum = ConfigManager.Current.BreakSpeedLimitMax;
            }
            else
            {
                BreakSpeedLimitPanel.Visibility = Visibility.Collapsed;
                MaxScrollSpeedSlider.Maximum = 2000;
            }
            MaxScrollSpeedSlider.Value = ConfigManager.Current.MaxScrollSpeed;
            MinStepSlider.Value = ConfigManager.Current.MinStep;
            BreakSpeedMaxSlider.Value = ConfigManager.Current.BreakSpeedLimitMax;
            UpdateAdvancedParamsVisibility();
            UpdateCurveParamsVisibility();
            
            Dispatcher.BeginInvoke(new Action(() =>
            {
                RefreshCurveControls();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
            
            EnableToggle.IsOn = ConfigManager.Current.IsEnabled;
            StartupToggle.IsOn = ConfigManager.Current.StartupEnabled;
            HideTrayIconToggle.IsOn = ConfigManager.Current.HideTrayIcon;
            UpdateTrayStatusText();
            SyncToggle.IsOn = ConfigManager.Current.IsSyncScrollEnabled;
            ReadingModeToggle.IsOn = ConfigManager.Current.IsReadingModeEnabled;
            FullscreenDisableToggle.IsOn = ConfigManager.Current.DisableInFullscreen;
            if (FeelPresetStatusText != null) FeelPresetStatusText.Text = "";
            
            _isUpdatingHotkeyInput = true;
            ReadingModeHotkeyInput.Text = ConfigManager.Current.ReadingModeHotkey;
            ToggleHotkeyInput.Text = ConfigManager.Current.ToggleHotkey;
            TriggerKeyInput.Text = ConfigManager.Current.TriggerKey;
            _isUpdatingHotkeyInput = false;
            CheckHotkeyConflicts();
            
            DelayStartToggle.IsOn = ConfigManager.Current.DelayStartEnabled;
            UpdateDelayStatusText();
            MiddleClickDelaySlider.Value = ConfigManager.Current.MiddleClickDelay;
            if (DelayStartToggle.IsOn)
            {
                DelaySliderPanel.Visibility = Visibility.Visible;
            }
            else
            {
                DelaySliderPanel.Visibility = Visibility.Collapsed;
            }
            
            if (ConfigManager.Current.TriggerMode == "Hold")
                RadioHoldDrag.IsChecked = true;
            else
                RadioClickToggle.IsChecked = true;
            StopOnReleaseToggle.IsOn = ConfigManager.Current.StopOnRelease;
            UpdateTriggerModePanels();

            if (ConfigManager.Current.IsWhitelistMode)
            {
                RadioWhitelist.IsChecked = true;
                FilterModeHelpText.Text = (string)FindResource("FilterWhitelistHelp");
            }
            else
            {
                RadioBlacklist.IsChecked = true;
                FilterModeHelpText.Text = (string)FindResource("FilterBlacklistHelp");
            }
            
            AppStatusToggle.IsOn = ConfigManager.Current.IsEnabled;

            foreach (ComboBoxItem item in LanguageCombo.Items)
            {
                if (item.Tag?.ToString() == ConfigManager.Current.Language)
                {
                    item.IsSelected = true;
                    break;
                }
            }

            foreach (ComboBoxItem item in PerformanceModeCombo.Items)
            {
                if (item.Tag?.ToString() == ConfigManager.Current.PerformanceMode.ToString())
                {
                    item.IsSelected = true;
                    break;
                }
            }

            CustomIconPathInput.Text = ConfigManager.Current.CustomIconPath;
            IconSizeSlider.Value = ConfigManager.Current.IconSize;

            RefreshBlacklist();
            RefreshSettingReadouts();
        }

        private void RefreshSettingReadouts()
        {
            var c = ConfigManager.Current;
            SpeedValueText.Text = $"{c.Sensitivity:F1}x";
            DeadzoneValueText.Text = $"{c.Deadzone}px";
            VerticalDeadzoneValueText.Text = $"{c.DeadzoneVertical}px";
            HorizontalDeadzoneValueText.Text = $"{c.DeadzoneHorizontal}px";
            IndependentSensitivityToggle.IsOn = c.UseIndependentSensitivity;
            VerticalSpeedValueText.Text = $"{c.SensitivityVertical:F1}x";
            HorizontalSpeedValueText.Text = $"{c.SensitivityHorizontal:F1}x";
            ReadingSpeedValueText.Text = $"{(int)c.ReadingModeSpeed} px/s";
            ReadingMaxSpeedValueText.Text = $"{(int)c.ReadingModeMaxSpeed} px/s";
            ReadingStepValueText.Text = $"{(int)c.ReadingModeSpeedStep} px/s";
            SmoothWheelDurationValueText.Text = $"{c.SmoothWheelDuration}ms";
            ExponentValueText.Text = $"{c.AccelerationExponent:F1}";
            LogBaseValueText.Text = $"{c.AccelerationLogBase:F1}";
            SigmoidMidpointValueText.Text = $"{c.SigmoidMidpoint:F2}";
            SigmoidSteepnessValueText.Text = $"{c.SigmoidSteepness:F1}";
            FrictionValueText.Text = $"{c.Friction:F1}";
            InertiaValueText.Text = $"{c.InertiaMultiplier:F1}x";
            ResponseTimeValueText.Text = $"{(int)(c.ResponseTime * 1000)}ms";
            AxisLockValueText.Text = $"{c.AxisLockRatio:F1}";
            SoftStartValueText.Text = $"{c.SoftStartRange}px";
            MaxScrollSpeedValueText.Text = $"{(int)c.MaxScrollSpeed} px/s";
            MinStepValueText.Text = $"{c.MinStep} px";
            BreakSpeedMaxValueText.Text = $"{(int)c.BreakSpeedLimitMax} px/s";
            MiddleClickDelayValueText.Text = $"{c.MiddleClickDelay}ms";
            IconSizeValueText.Text = $"{c.IconSize}px";
            UpdateSensitivityPanelVisibility();
            UpdateDeadzonePanelVisibility();
            UpdateAdvancedParamsVisibility();
            UpdateCurveParamsVisibility();
            UpdateCurveProbe();
            UpdateDelayStatusText();
            UpdateTrayStatusText();
            UpdatePerformanceHintText();
        }

        /// <summary>
        /// Shows the concrete effect of the selected performance mode so the option is
        /// transparent instead of a mysterious "make it faster" switch.
        /// </summary>
        private void UpdatePerformanceHintText()
        {
            if (PerformanceHintText == null) return;
            var mode = ConfigManager.Current.PerformanceMode;
            int tickRate = PerformanceTuning.GetTickRate(mode);
            int cap = PerformanceTuning.GetOverlayFpsCap(mode);
            string overlay = cap > 0
                ? $"{cap} fps"
                : FindResource("PerfOverlayUncapped") as string ?? "display refresh rate";
            string format = FindResource("PerfModeHintFormat") as string ?? "Current: scroll pump {0} Hz · overlay cap {1}";
            PerformanceHintText.Text = string.Format(format, tickRate, overlay);
        }

        private void SetupNavigation()
        {
            BuildNavRegistry();
            foreach (var entry in _navEntries)
            {
                string key = entry.Key;
                entry.Button.Checked += (s, e) => NavigateTo(key);
            }
            UpdateNavGroups(false);
        }

        private void BuildNavRegistry()
        {
            if (_navRegistryReady) return;
            _navRegistryReady = true;
            _navEntries.Add(new NavEntry { Key = "General", Button = NavGeneral, Page = PageGeneral });
            _navEntries.Add(new NavEntry { Key = "Behavior", Button = NavBehavior, Page = PageBehavior, Group = NavGroupScroll });
            _navEntries.Add(new NavEntry { Key = "Motion", Button = NavMotion, Page = PageMotion, Group = NavGroupScroll });
            _navEntries.Add(new NavEntry { Key = "Advanced", Button = NavAdvanced, Page = PageAdvanced, Group = NavGroupScroll });
            _navEntries.Add(new NavEntry { Key = "Filter", Button = NavFilter, Page = PageFilter, Group = NavGroupApps });
            _navEntries.Add(new NavEntry { Key = "Shortcuts", Button = NavShortcuts, Page = PageShortcuts, Group = NavGroupApps });
            _navEntries.Add(new NavEntry { Key = "ConfigDiag", Button = NavConfigDiag, Page = PageConfigDiag });
            _navEntries.Add(new NavEntry { Key = "About", Button = NavAbout, Page = PageAbout });
        }

        private NavEntry? FindNavEntry(string key)
        {
            BuildNavRegistry();
            foreach (var entry in _navEntries)
                if (entry.Key == key) return entry;
            return null;
        }

        /// <summary>Shows/hides the indented child panels driven by the group header chevrons.</summary>
        private void UpdateNavGroups(bool repositionIndicator)
        {
            if (GroupScrollPanel != null && NavGroupScroll != null)
                GroupScrollPanel.Visibility = NavGroupScroll.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            if (GroupAppsPanel != null && NavGroupApps != null)
                GroupAppsPanel.Visibility = NavGroupApps.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            if (repositionIndicator)
                Dispatcher.BeginInvoke(new Action(() => MoveNavigationIndicator(false)), DispatcherPriority.Loaded);
        }

        private void NavGroupToggle_Click(object sender, RoutedEventArgs e)
        {
            // Collapsing the group that owns the active page would strand the page and its
            // blue indicator: navigate back to the overview first, then collapse cleanly.
            if (sender is ToggleButton toggle && toggle.IsChecked != true)
            {
                var active = FindNavEntry(_currentPage);
                if (active?.Group == toggle && NavGeneral.IsChecked != true)
                    NavGeneral.IsChecked = true;
            }
            UpdateNavGroups(true);
        }

        /// <summary>Expands the owning group if the active page lives inside a collapsed group.</summary>
        private bool EnsureGroupExpanded(NavEntry entry)
        {
            if (entry.Group == null || entry.Group.IsChecked == true) return false;
            entry.Group.IsChecked = true;
            UpdateNavGroups(false);
            return true;
        }

        private void SetupEventHandlers()
        {
            if (CurveEditorControl != null)
                CurveEditorControl.ProbeChanged += (s, e) => UpdateCurveProbe(e.X, e.Y);

            EnableToggle.IsOnChanged += (s, e) => 
            {
                if (_isInitializing) return;
                ConfigManager.Current.IsEnabled = EnableToggle.IsOn;
                if (_manager != null) _manager.IsEnabled = EnableToggle.IsOn;
                ConfigManager.Save();
                // Sync with AppStatusToggle
                if (AppStatusToggle.IsOn != EnableToggle.IsOn)
                    AppStatusToggle.IsOn = EnableToggle.IsOn;
            };

            StartupToggle.IsOnChanged += (s, e) =>
            {
                if (_isInitializing || _isRevertingStartupToggle) return;
                bool requested = StartupToggle.IsOn;
                if (!SetStartup(requested))
                {
                    // Never persist a promise the OS rejected. ToggleSwitch only fires for
                    // real user changes, so reverting here cannot recurs indefinitely.
                    _isRevertingStartupToggle = true;
                    try { StartupToggle.IsOn = ConfigManager.Current.StartupEnabled; }
                    finally { _isRevertingStartupToggle = false; }
                    WpfMessageBox.Show(
                        FindResource("ErrStartupFailed") as string ?? "Could not update Start with Windows.",
                        FindResource("ErrTitle") as string ?? "Error",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                ConfigManager.Current.StartupEnabled = requested;
                ConfigManager.Save();
            };

            HideTrayIconToggle.IsOnChanged += (s, e) =>
            {
                if (_isInitializing) return;
                ConfigManager.Current.HideTrayIcon = HideTrayIconToggle.IsOn;
                UpdateTrayStatusText();
                ConfigManager.Save();
            };

            SyncToggle.IsOnChanged += (s, e) => 
            {
                if (_isInitializing) return;
                ConfigManager.Current.IsSyncScrollEnabled = SyncToggle.IsOn;
                if (_engine != null) _engine.IsSyncEnabled = SyncToggle.IsOn;
                ConfigManager.Save();
            };

            ReadingModeToggle.IsOnChanged += (s, e) => 
            {
                if (_isInitializing) return;
                ConfigManager.Current.IsReadingModeEnabled = ReadingModeToggle.IsOn;
                ConfigManager.Save();
            };

            AppStatusToggle.IsOnChanged += (s, e) =>
            {
                if (_isInitializing) return;
                ConfigManager.Current.IsEnabled = AppStatusToggle.IsOn;
                if (_manager != null) _manager.IsEnabled = AppStatusToggle.IsOn;
                ConfigManager.Save();
                // Sync with EnableToggle
                if (EnableToggle.IsOn != AppStatusToggle.IsOn)
                    EnableToggle.IsOn = AppStatusToggle.IsOn;
            };

            RadioClickToggle.Checked += (s, e) =>
            {
                if (_isInitializing) return;
                ConfigManager.Current.TriggerMode = "Toggle";
                UpdateTriggerModePanels();
                ConfigManager.Save();
            };
            RadioHoldDrag.Checked += (s, e) =>
            {
                if (_isInitializing) return;
                ConfigManager.Current.TriggerMode = "Hold";
                UpdateTriggerModePanels();
                ConfigManager.Save();
            };

            RadioBlacklist.Checked += RadioFilterMode_Changed;
            RadioWhitelist.Checked += RadioFilterMode_Changed;

        }

        private void NavigateTo(string page)
        {
            if (PageGeneral == null || _currentPage == page) return;
            if (page == "ConfigDiag") RefreshDiagnostics();

            // 确定导航方向（按注册表顺序，而不是硬编码数组）
            BuildNavRegistry();
            int oldIndex = -1, newIndex = -1;
            for (int i = 0; i < _navEntries.Count; i++)
            {
                if (_navEntries[i].Key == _currentPage) oldIndex = i;
                if (_navEntries[i].Key == page) newIndex = i;
            }
            bool goingForward = newIndex >= oldIndex;
            bool animate = SystemParameters.ClientAreaAnimation && IsVisible;

            var newPage = GetPage(page);
            if (newPage == null) return;

            // Collapse every other page before showing the target. The pages overlap in a
            // single Grid; keeping old and new visible during a transition made the
            // ScrollViewer measure both trees and jump its extent/scrollbar. A single-page
            // slide + fade keeps the layout stable and allows rapid clicks to interrupt
            // the previous animation instead of being dropped.
            foreach (var entry in _navEntries)
            {
                var other = entry.Page;
                if (other == null || ReferenceEquals(other, newPage)) continue;
                other.BeginAnimation(OpacityProperty, null);
                other.Opacity = 1;
                other.Visibility = Visibility.Collapsed;
                if (other.RenderTransform is TranslateTransform oldTransform)
                {
                    oldTransform.BeginAnimation(TranslateTransform.XProperty, null);
                    oldTransform.BeginAnimation(TranslateTransform.YProperty, null);
                    oldTransform.X = 0;
                    oldTransform.Y = 0;
                }
            }

            var transform = newPage.RenderTransform as TranslateTransform;
            if (transform == null || transform.IsFrozen)
            {
                transform = new TranslateTransform();
                newPage.RenderTransform = transform;
            }
            transform.BeginAnimation(TranslateTransform.XProperty, null);
            transform.BeginAnimation(TranslateTransform.YProperty, null);
            newPage.BeginAnimation(OpacityProperty, null);
            // Base values are the settled state; animations stop at completion so rapid
            // navigation never leaves a stale offset behind.
            transform.X = 0;
            transform.Y = 0;
            newPage.Opacity = 1;
            newPage.Visibility = Visibility.Visible;
            _currentPage = page;
            UpdatePageHeader();
            UpdateActiveNavigation();

            if (!animate)
            {
                ContentScroller.ScrollToVerticalOffset(0);
                return;
            }

            const double slideOffset = 14.0;
            TimeSpan duration = TimeSpan.FromMilliseconds(150);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            double fromX = goingForward ? slideOffset : -slideOffset;

            transform.BeginAnimation(TranslateTransform.XProperty,
                new DoubleAnimation(fromX, 0, duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
            transform.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(6, 0, duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
            var fadeIn = new DoubleAnimation(0, 1, duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop };
            fadeIn.Completed += (s, e) =>
            {
                if (_currentPage == page) ContentScroller.ScrollToVerticalOffset(0);
            };
            newPage.BeginAnimation(OpacityProperty, fadeIn);
            ContentScroller.ScrollToVerticalOffset(0);
        }

        private void UpdatePageHeader()
        {
            try
            {
                PageTitle.MaxWidth = Math.Max(180, MainWindow.ActualWidth - 216 - 56);
                PageTitle.TextTrimming = TextTrimming.CharacterEllipsis;
                PageTitle.TextWrapping = TextWrapping.NoWrap;
                PageTitle.Text = FindResource($"PageTitle.{_currentPage}") as string ?? FindResource($"Nav{_currentPage}") as string ?? _currentPage;
                PageTitle.FontSize = 26;
                PageSubtitle.Text = FindResource($"Nav{_currentPage}Desc") as string ?? string.Empty;
            }
            catch
            {
                PageTitle.Text = _currentPage;
                PageSubtitle.Text = string.Empty;
            }
        }

        /// <summary>
        /// Re-applies resource-backed text after the UI language changes at runtime.
        /// Plain TextBlocks bound with DynamicResource update themselves; text that is
        /// assigned in code (page header, status lines, filter help) must be refreshed here.
        /// </summary>
        private string _lastIndicatorPage = "";
        private double _navIndicatorY = double.NaN;

        private void UpdateActiveNavigation()
        {
            BuildNavRegistry();
            NavEntry? selected = null;
            foreach (var entry in _navEntries)
            {
                bool active = entry.Key == _currentPage;
                entry.Button.IsChecked = active;
                if (active) selected = entry;
            }
            if (selected == null || NavIndicator == null || !IsLoaded) return;
            bool animate = _lastIndicatorPage.Length > 0 && _lastIndicatorPage != _currentPage;
            _lastIndicatorPage = _currentPage;
            if (EnsureGroupExpanded(selected))
            {
                // Children need one layout pass after becoming visible before their position is valid.
                var targetButton = selected.Button;
                Dispatcher.BeginInvoke(new Action(() => MoveNavigationIndicator(animate, targetButton)), DispatcherPriority.Loaded);
                return;
            }
            MoveNavigationIndicator(animate, selected.Button);
        }

        private void MoveNavigationIndicator(bool animate, System.Windows.Controls.RadioButton? selected = null)
        {
            if (NavIndicator == null || selected == null)
                selected = FindNavEntry(_currentPage)?.Button ?? NavGeneral;
            var indicator = NavIndicator;
            if (selected == null || selected.ActualHeight <= 0 || NavigationHost == null || indicator == null) return;

            // The blue bar follows the selected row's left edge: top-level items sit at x=0,
            // indented child items start to the right of the group guide line.
            double targetX = selected.TranslatePoint(new Point(0, 0), NavigationHost).X;
            indicator.Margin = new Thickness(targetX, 0, 0, 0);

            double targetY = selected.TranslatePoint(new Point(0, (selected.ActualHeight - indicator.Height) / 2), NavigationHost).Y;
            double fromY = NavIndicatorSlide.Y;
            NavIndicatorSlide.BeginAnimation(TranslateTransform.YProperty, null);
            NavIndicatorSlide.Y = fromY;
            NavIndicatorScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            NavIndicatorScale.ScaleY = 1;
            bool motion = animate && !double.IsNaN(_navIndicatorY) && SystemParameters.ClientAreaAnimation;
            if (!motion)
            {
                NavIndicatorSlide.Y = targetY;
                _navIndicatorY = targetY;
                return;
            }

            double distance = Math.Abs(targetY - fromY);
            var duration = TimeSpan.FromMilliseconds(Math.Clamp(190 + distance * 0.65, 190, 310));
            NavIndicatorSlide.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(fromY, targetY, duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            // A short stretch and settle echoes the nav highlight in WinUI without any blur or glow.
            var settle = new DoubleAnimationUsingKeyFrames { Duration = duration };
            settle.KeyFrames.Add(new EasingDoubleKeyFrame(1.25, KeyTime.FromPercent(0.32)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
            settle.KeyFrames.Add(new EasingDoubleKeyFrame(0.9, KeyTime.FromPercent(0.66)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut } });
            settle.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromPercent(1.0)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            NavIndicatorScale.BeginAnimation(ScaleTransform.ScaleYProperty, settle);
            _navIndicatorY = targetY;
        }

        private void UpdateAutomationNames()
        {
            var labels = new (DependencyObject Control, string Key)[]
            {
                (DarkModeToggle, "LabelDarkMode"), (FollowSystemToggle, "LabelFollowSystemTheme"),
                (EnableToggle, "CheckEnable"), (StartupToggle, "CheckStartup"), (HideTrayIconToggle, "LabelHideTrayIcon"),
                (SyncToggle, "CheckSyncScroll"), (ReadingModeToggle, "CheckReadingMode"),
                (FullscreenDisableToggle, "LabelDisableFullscreen"),
                (StopOnReleaseToggle, "LabelStopOnRelease"),
                (SmoothWheelToggle, "LabelSmoothWheel"), (DelayStartToggle, "LabelDelayStart"),
                (IndependentSensitivityToggle, "LabelIndependentSensitivity"), (BreakSpeedLimitToggle, "LabelBreakSpeedLimit"),
                (IndependentDeadzoneToggle, "LabelIndependentDeadzone"),
                (InvertVerticalToggle, "LabelInvertVertical"), (InvertHorizontalToggle, "LabelInvertHorizontal"),
                (AdvancedSettingsToggle, "AdvancedToggleTitle"), (ProfileCustomToggle, "LabelProfileCustom"),
                (AppStatusToggle, "LabelAppStatus"),
                (LanguageCombo, "LabelDisplayLanguage"), (PerformanceModeCombo, "LabelPerformanceMode"),
                (AccelerationCurveCombo, "LabelCurveType"), (SmoothWheelSlider, "LabelSmoothWheelDuration"),
                (MiddleClickDelaySlider, "LabelDelayValue"), (SpeedSlider, "LabelScrollSpeed"),
                (VerticalSpeedSlider, "LabelVerticalSpeed"), (HorizontalSpeedSlider, "LabelHorizontalSpeed"),
                (DeadzoneSlider, "LabelDeadzone"), (BreakSpeedMaxSlider, "LabelBreakSpeedMax"),
                (VerticalDeadzoneSlider, "LabelVerticalDeadzone"), (HorizontalDeadzoneSlider, "LabelHorizontalDeadzone"),
                (ReadingSpeedSlider, "LabelReadingSpeed"), (ReadingMaxSpeedSlider, "LabelReadingMaxSpeed"),
                (ReadingStepSlider, "LabelReadingStep"),
                (ExponentSlider, "LabelExponent"), (LogBaseSlider, "LabelLogBase"),
                (SigmoidMidpointSlider, "LabelSigmoidMidpoint"), (SigmoidSteepnessSlider, "LabelSigmoidSteepness"),
                (FrictionSlider, "LabelFriction"), (InertiaSlider, "LabelInertia"),
                (ResponseTimeSlider, "LabelResponseTime"), (AxisLockSlider, "LabelAxisLock"),
                (SoftStartSlider, "LabelSoftStart"), (MinStepSlider, "LabelMinStep"),
                (MaxScrollSpeedSlider, "LabelMaxScrollSpeed"), (ProfileSensitivitySlider, "LabelScrollSpeed"),
                (ProfileDeadzoneSlider, "LabelDeadzone"), (CustomIconPathInput, "LabelCustomIcon"),
                (IconSizeSlider, "LabelIconSize"), (BlacklistInput, "TipProcessName"),
                (ToggleHotkeyInput, "LabelToggleHotkey"), (TriggerKeyInput, "LabelTriggerKey"),
                (ReadingModeHotkeyInput, "LabelReadingModeHotkey")
            };
            foreach (var (control, key) in labels)
                AutomationProperties.SetName(control, FindResource(key) as string ?? key);
        }

        private void UpdateLocalizedTexts()
        {
            UpdateAutomationNames();
            UpdatePageHeader();
            UpdateTrayStatusText();
            UpdateDelayStatusText();
            UpdatePerformanceHintText();
            UpdateCurveProbe();
            if (RadioWhitelist?.IsChecked == true)
                FilterModeHelpText.Text = FindResource("FilterWhitelistHelp") as string ?? string.Empty;
            else
                FilterModeHelpText.Text = FindResource("FilterBlacklistHelp") as string ?? string.Empty;
        }
        
        private StackPanel? GetPage(string page)
        {
            return FindNavEntry(page)?.Page;
        }

        private void SetupDarkMode()
        {
            _isDarkMode = ConfigManager.Current.IsDarkMode;
            DarkModeToggle.IsOn = _isDarkMode;

            // The native title bar and Mica backdrop can only be configured once the HWND exists.
            SourceInitialized += (s, e) =>
            {
                ThemeManager.SetWindowFrameTheme(this, _isDarkMode);
                ApplyBackdrop();
            };

            ThemeManager.SetWindowFrameTheme(this, _isDarkMode);
            ApplyBackdrop();

            DarkModeToggle.IsOnChanged += (s, e) =>
            {
                if (_isInitializing || _isApplyingSystemTheme) return;

                // A manual choice turns off "follow system theme".
                if (ConfigManager.Current.FollowSystemTheme)
                {
                    ConfigManager.Current.FollowSystemTheme = false;
                    FollowSystemToggle.IsOn = false;
                    ConfigManager.Save();
                }

                ApplyThemeAndSync(DarkModeToggle.IsOn);
            };

            // Follow system theme: react to OS light/dark changes while running
            FollowSystemToggle.IsOnChanged += (s, e) =>
            {
                if (_isInitializing) return;
                ConfigManager.Current.FollowSystemTheme = FollowSystemToggle.IsOn;
                ConfigManager.Save();
                if (FollowSystemToggle.IsOn) ApplySystemTheme();
            };
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            LanguageManager.LanguageChanged += OnLanguageChanged;
            ConfigManager.Current.PropertyChanged += OnExternalPreferenceChanged;
        }

        private void OnExternalPreferenceChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(AppConfig.IsEnabled)) return;
            Dispatcher.InvokeAsync(() =>
            {
                bool enabled = ConfigManager.Current.IsEnabled;
                if (EnableToggle.IsOn != enabled) EnableToggle.IsOn = enabled;
                if (AppStatusToggle.IsOn != enabled) AppStatusToggle.IsOn = enabled;
            });
        }

        private void OnLanguageChanged(object? sender, EventArgs e)
        {
            Dispatcher.InvokeAsync(UpdateLocalizedTexts);
        }

        private void OnUserPreferenceChanged(object? sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
        {
            if (e.Category != Microsoft.Win32.UserPreferenceCategory.General) return;
            Dispatcher.InvokeAsync(() =>
            {
                if (ConfigManager.Current.FollowSystemTheme) ApplySystemTheme();
            });
        }

        private void ApplyThemeAndSync(bool isDark)
        {
            ThemeManager.ApplyTheme(isDark);
            _isDarkMode = isDark;
            ThemeManager.SetWindowFrameTheme(this, isDark);
            RefreshCurveControls();
            ApplyBackdrop();
        }

        private void ApplySystemTheme()
        {
            bool dark = ThemeManager.IsSystemDarkMode();
            if (_isDarkMode == dark) return;

            _isApplyingSystemTheme = true;
            try
            {
                ApplyThemeAndSync(dark);
                DarkModeToggle.IsOn = dark;
            }
            finally
            {
                _isApplyingSystemTheme = false;
            }
        }

        /// <summary>
        /// Mica follows the OS app mode, so only enable it when the in-app theme matches
        /// the system theme; otherwise keep the plain opaque background.
        /// </summary>
        private void ApplyBackdrop()
        {
            if (_isDarkMode == ThemeManager.IsSystemDarkMode()
                && ThemeManager.TryApplyBackdrop(this, ThemeManager.BackdropType.Mica))
            {
                // The palette surfaces are opaque; clearing only Window.Background produced a bright Mica window.
                SetResourceReference(BackgroundProperty, "Brush.Background");
            }
            else
            {
                ThemeManager.RemoveBackdrop(this);
                SetResourceReference(BackgroundProperty, "Brush.Background");
            }
        }

        private static readonly TimeSpan UpdateCheckInterval = TimeSpan.FromHours(24);

        private async void CheckUpdateOnStartup()
        {
            try
            {
                // Throttle the automatic check to once per day; the manual button is unlimited.
                long lastTicks = ConfigManager.Current.LastUpdateCheckTicks;
                long elapsedTicks = DateTime.UtcNow.Ticks - lastTicks;
                // A clock rollback makes elapsed negative. Treat that as due once so a stale
                // future timestamp cannot suspend automatic checks until the clock catches up.
                if (lastTicks > 0 && elapsedTicks >= 0 && elapsedTicks < UpdateCheckInterval.Ticks)
                {
                    ShowUpdateBadgeIfKnown();
                    return;
                }

                var r = await UpdateManager.CheckForUpdatesAsync();
                if (r.Failure != UpdateManager.UpdateFailure.None) return;

                ConfigManager.Current.LastUpdateCheckTicks = DateTime.UtcNow.Ticks;
                bool announce = r.HasUpdate && !IsUpdateSkipped(r.LatestTag);
                ConfigManager.Current.LatestAvailableUpdateTag = announce ? r.LatestTag : "";
                ConfigManager.Save();
                _latestUpdateResult = announce ? r : null;
                ShowUpdateBadgeIfKnown();
            }
            catch { }
        }

        /// <summary>True while the user has chosen "不更新" for this exact release tag.</summary>
        private static bool IsUpdateSkipped(string tag) =>
            !string.IsNullOrWhiteSpace(tag)
            && string.Equals(ConfigManager.Current.SkippedUpdateTag?.Trim(), tag.Trim(), StringComparison.OrdinalIgnoreCase);

        private UpdateManager.UpdateCheckResult? _latestUpdateResult;

        private void ShowUpdateBadgeIfKnown()
        {
            if (UpdateBadgeText == null || UpdateBadgeBorder == null) return;

            string tag = _latestUpdateResult?.LatestTag ?? "";
            if (tag.Length == 0)
            {
                string savedTag = ConfigManager.Current.LatestAvailableUpdateTag;
                string versionText = savedTag.Trim().TrimStart('v', 'V').Split('-')[0];
                var currentVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                if (Version.TryParse(versionText, out var parsed) && currentVersion != null)
                {
                    var cachedVersion = new Version(parsed.Major, parsed.Minor, Math.Max(0, parsed.Build), Math.Max(0, parsed.Revision));
                    if (cachedVersion > currentVersion) tag = savedTag;
                }
            }
            if (tag.Length > 0)
            {
                UpdateBadgeText.Text = string.Format(
                    (string)FindResource("UpdateAvailableBadge"), tag);
                UpdateBadgeBorder.Visibility = Visibility.Visible;
            }
            else
            {
                UpdateBadgeBorder.Visibility = Visibility.Collapsed;
            }
        }

        private void RefreshBlacklist()
        {
            BlacklistList.ItemsSource = null;
            BlacklistList.ItemsSource = ConfigManager.Current.AppProfiles;
        }

        private void RadioFilterMode_Changed(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            if (RadioWhitelist == null) return;

            if (RadioWhitelist.IsChecked == true)
            {
                ConfigManager.Current.IsWhitelistMode = true;
                FilterModeHelpText.Text = (string)FindResource("FilterWhitelistHelp");
            }
            else
            {
                ConfigManager.Current.IsWhitelistMode = false;
                FilterModeHelpText.Text = (string)FindResource("FilterBlacklistHelp");
            }
            ConfigManager.Save();
        }

        private void BrowseApp_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Executables (*.exe)|*.exe|All files (*.*)|*.*",
                Title = (string)FindResource("DlgSelectApp")
            };

            if (dialog.ShowDialog() == true)
                AddProcessFromPath(dialog.FileName);
        }

        private void BlacklistList_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                foreach (string file in files)
                {
                    if (file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        AddProcessFromPath(file);
                }
            }
        }

        private void AddProcessFromPath(string path)
        {
            try
            {
                string processName = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!string.IsNullOrWhiteSpace(processName))
                {
                    _windowManager.AddProfile(processName);
                    RefreshBlacklist();
                }
            }
            catch { }
        }

        private void AddBlacklist_Click(object sender, RoutedEventArgs e)
        {
            string processName = BlacklistInput.Text.Trim();
            if (!string.IsNullOrWhiteSpace(processName))
            {
                if (processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    processName = processName.Substring(0, processName.Length - 4);

                _windowManager.AddProfile(processName);
                BlacklistInput.Text = "";
                RefreshBlacklist();
            }
        }

        private void RemoveBlacklist_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string processName)
            {
                _windowManager.RemoveProfile(processName);
                RefreshBlacklist();
            }
        }

        #region Per-app profile editor

        private bool _isLoadingProfileEditor = false;

        private void BlacklistList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateProfileEditor();
        }

        private void UpdateProfileEditor()
        {
            if (ProfileEditorCard == null) return;

            if (BlacklistList.SelectedItem is not AppProfile profile)
            {
                ProfileEditorCard.Visibility = Visibility.Collapsed;
                return;
            }

            ProfileEditorCard.Visibility = Visibility.Visible;
            ProfileEditorTitle.Text = profile.ProcessName;

            _isLoadingProfileEditor = true;
            ProfileCustomToggle.IsOn = profile.UseCustomSettings;
            ProfileSensitivitySlider.Value = profile.Sensitivity;
            ProfileDeadzoneSlider.Value = profile.Deadzone;
            ProfileDisableSmoothWheelToggle.IsOn = profile.DisableSmoothWheel;
            ProfileSensitivityValueText.Text = $"{profile.Sensitivity:F1}x";
            ProfileDeadzoneValueText.Text = $"{profile.Deadzone}px";
            _isLoadingProfileEditor = false;

            UpdateProfileEditorEnabled();
        }

        /// <summary>
        /// Re-syncs the motion controls after a preset was applied from outside (tray menu)
        /// so the open Settings window never shows stale slider/curve values.
        /// </summary>
        public void RefreshMotionFromConfig()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(RefreshMotionFromConfig));
                return;
            }
            _isInitializing = true;
            try
            {
                ApplyConfigToControls();
                RefreshCurveControls();
            }
            finally
            {
                _isInitializing = false;
            }
            if (FeelPresetStatusText != null) FeelPresetStatusText.Text = "";
        }

        private void UpdateProfileEditorEnabled()
        {
            bool custom = ProfileCustomToggle.IsOn;
            ProfileSensitivitySlider.IsEnabled = custom;
            ProfileDeadzoneSlider.IsEnabled = custom;
        }

        private void ProfileCustomToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            if (_isLoadingProfileEditor) return;
            if (BlacklistList.SelectedItem is AppProfile profile)
            {
                profile.UseCustomSettings = ProfileCustomToggle.IsOn;
                UpdateProfileEditorEnabled();
                ConfigManager.Save();
            }
        }

        private void ProfileSensitivitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            if (_isLoadingProfileEditor) return;
            if (BlacklistList.SelectedItem is AppProfile profile)
            {
                profile.Sensitivity = (float)e.NewValue;
                if (ProfileSensitivityValueText != null)
                    ProfileSensitivityValueText.Text = $"{profile.Sensitivity:F1}x";
                ConfigManager.DebouncedSave();
            }
        }

        private void ProfileDeadzoneSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            if (_isLoadingProfileEditor) return;
            if (BlacklistList.SelectedItem is AppProfile profile)
            {
                profile.Deadzone = (int)e.NewValue;
                if (ProfileDeadzoneValueText != null)
                    ProfileDeadzoneValueText.Text = $"{profile.Deadzone}px";
                ConfigManager.DebouncedSave();
            }
        }

        private void ProfileDisableSmoothWheelToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            if (_isLoadingProfileEditor) return;
            if (BlacklistList.SelectedItem is AppProfile profile)
            {
                profile.DisableSmoothWheel = e.NewValue;
                ConfigManager.Save();
            }
        }

        #endregion

        #region Window placement

        private void ApplySavedWindowPlacement()
        {
            var c = ConfigManager.Current;

            if (!double.IsNaN(c.WindowWidth) && c.WindowWidth >= 400)
                Width = c.WindowWidth;
            if (!double.IsNaN(c.WindowHeight) && c.WindowHeight >= 300)
                Height = c.WindowHeight;

            if (!double.IsNaN(c.WindowLeft) && !double.IsNaN(c.WindowTop)
                && IsPlacementOnScreen(c.WindowLeft, c.WindowTop))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = c.WindowLeft;
                Top = c.WindowTop;
            }
        }

        private static bool IsPlacementOnScreen(double x, double y)
        {
            double virtLeft = SystemParameters.VirtualScreenLeft;
            double virtTop = SystemParameters.VirtualScreenTop;
            double virtRight = virtLeft + SystemParameters.VirtualScreenWidth;
            double virtBottom = virtTop + SystemParameters.VirtualScreenHeight;
            // Keep a good chunk of the title bar reachable on the visible desktop
            return x >= virtLeft - 100 && x <= virtRight - 150
                && y >= virtTop && y <= virtBottom - 40;
        }

        private void SaveWindowPlacement()
        {
            // A minimized/maximized window does not carry usable normal bounds.
            if (WindowState != WindowState.Normal) return;

            var c = ConfigManager.Current;
            c.WindowLeft = Left;
            c.WindowTop = Top;
            c.WindowWidth = ActualWidth;
            c.WindowHeight = ActualHeight;
            ConfigManager.Save();
        }

        #endregion

        private void TriggerKeyInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TriggerKeyInput == null || _isUpdatingHotkeyInput) return;
            
            string key = TriggerKeyInput.Text.Trim();
            ConfigManager.Current.TriggerKey = key;
            ConfigManager.Save();
            CheckHotkeyConflicts();
        }

        private void ReadingModeHotkeyInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ReadingModeHotkeyInput == null || _isUpdatingHotkeyInput) return;

            string key = ReadingModeHotkeyInput.Text.Trim();
            ConfigManager.Current.ReadingModeHotkey = key;
            ConfigManager.Save();
            CheckHotkeyConflicts();
        }

        private void ToggleHotkeyInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ToggleHotkeyInput == null || _isUpdatingHotkeyInput) return;

            string key = ToggleHotkeyInput.Text.Trim();
            ConfigManager.Current.ToggleHotkey = key;
            ConfigManager.Save();
            CheckHotkeyConflicts();
        }

        private void UpdateTrayStatusText()
        {
            if (TrayStatusText == null) return;
            if (HideTrayIconToggle.IsOn)
            {
                TrayStatusText.Text = (string)FindResource("TrayStatusHidden.Localized");
                TrayStatusText.Foreground = (Brush)FindResource("Brush.Text.Secondary");
            }
            else
            {
                TrayStatusText.Text = (string)FindResource("TrayStatusVisible.Localized");
                TrayStatusText.Foreground = (Brush)FindResource("Brush.Accent");
            }
        }

        private void CheckHotkeyConflicts()
        {
            string readingKey = ConfigManager.Current.ReadingModeHotkey?.Trim() ?? "";
            string triggerKey = ConfigManager.Current.TriggerKey?.Trim() ?? "";
            string toggleKey = ConfigManager.Current.ToggleHotkey?.Trim() ?? "";

            var keys = new[] { readingKey, triggerKey, toggleKey };
            if (keys.All(string.IsNullOrEmpty)) return;

            bool conflict = false;
            string[] keyNames = { readingKey, triggerKey, toggleKey };

            for (int i = 0; i < keyNames.Length; i++)
            {
                for (int j = i + 1; j < keyNames.Length; j++)
                {
                    if (!string.IsNullOrEmpty(keyNames[i]) && !string.IsNullOrEmpty(keyNames[j])
                        && HotkeyMatcher.AreKeysEqual(keyNames[i], keyNames[j]))
                    {
                        conflict = true;
                        break;
                    }
                }
                if (conflict) break;
            }

            if (conflict)
            {
                // Inline warning instead of a modal — typing in a TextBox fires
                // TextChanged per keystroke and would spam dialogs.
                if (HotkeyConflictText != null)
                    HotkeyConflictText.Visibility = Visibility.Visible;
            }
            else if (HotkeyConflictText != null)
            {
                HotkeyConflictText.Visibility = Visibility.Collapsed;
            }
        }

        private void DelayStartToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            UpdateDelayStatusText();
            ConfigManager.Current.DelayStartEnabled = e.NewValue;
            if (e.NewValue)
            {
                if (ConfigManager.Current.MiddleClickDelay <= 0)
                    ConfigManager.Current.MiddleClickDelay = (int)MiddleClickDelaySlider.Value;
                if (MiddleClickDelayValueText != null) MiddleClickDelayValueText.Text = $"{ConfigManager.Current.MiddleClickDelay}ms";
                DelaySliderPanel.Visibility = Visibility.Visible;
                var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
                DelaySliderPanel.BeginAnimation(OpacityProperty, anim);
            }
            else
            {
                DelaySliderPanel.Visibility = Visibility.Collapsed;
            }
            ConfigManager.Save();
        }

        private void UpdateDelayStatusText()
        {
            if (DelayStatusText == null) return;
            if (DelayStartToggle.IsOn)
            {
                DelayStatusText.Text = (string)FindResource("DelayStatusOn");
                DelayStatusText.Foreground = (Brush)FindResource("Brush.Accent");
            }
            else
            {
                DelayStatusText.Text = (string)FindResource("DelayStatusOff");
                DelayStatusText.Foreground = (Brush)FindResource("Brush.Text.Secondary");
            }
        }

        private void MiddleClickDelaySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            int value = (int)e.NewValue;
            ConfigManager.Current.MiddleClickDelay = value;
            if (MiddleClickDelayValueText != null) MiddleClickDelayValueText.Text = $"{value}ms";
            ConfigManager.DebouncedSave();
        }

        private void ApplyTriggerKeyPreset(string key)
        {
            _isUpdatingHotkeyInput = true;
            TriggerKeyInput.Text = key;
            _isUpdatingHotkeyInput = false;
            ConfigManager.Current.TriggerKey = key;
            ConfigManager.Save();
            CheckHotkeyConflicts();
        }

        private void TriggerKeyPreset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;

            var presets = new (string key, string label)[]
            {
                ("MiddleMouse", FindResource("KeyMiddleMouse") as string ?? "MiddleMouse"),
                ("Alt+MiddleMouse", FindResource("KeyAltMiddle") as string ?? "Alt+MiddleMouse"),
                ("XButton1", FindResource("KeyXButton1") as string ?? "XButton1"),
                ("XButton2", FindResource("KeyXButton2") as string ?? "XButton2"),
                ("F1", "F1"),
                ("F2", "F2"),
                ("F3", "F3"),
                ("F4", "F4")
            };

            var menu = new System.Windows.Controls.ContextMenu
            {
                PlacementTarget = btn,
                Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom
            };

            foreach (var (key, label) in presets)
            {
                var item = new System.Windows.Controls.MenuItem { Header = label, Tag = key };
                if (!string.IsNullOrWhiteSpace(ConfigManager.Current.TriggerKey)
                    && HotkeyMatcher.AreKeysEqual(ConfigManager.Current.TriggerKey, key))
                {
                    item.FontWeight = FontWeights.SemiBold;
                }
                item.Click += (s, args) => ApplyTriggerKeyPreset(key);
                menu.Items.Add(item);
            }

            menu.IsOpen = true;
        }

        private void TriggerKeyPreset_Select(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string key)
                ApplyTriggerKeyPreset(key);
        }

        private void BtnListen_Click(object sender, RoutedEventArgs e)
        {
            if (_isListening)
            {
                _isUpdatingHotkeyInput = true;
                TriggerKeyInput.Text = _previousTriggerKey;
                _isUpdatingHotkeyInput = false;
                StopListening();
                return;
            }

            StartListening();
        }

        private void BtnReadingModeListen_Click(object sender, RoutedEventArgs e)
        {
            if (_isReadingModeListening)
            {
                _isUpdatingHotkeyInput = true;
                ReadingModeHotkeyInput.Text = _previousReadingModeHotkey;
                _isUpdatingHotkeyInput = false;
                StopReadingModeListening();
                return;
            }

            StartReadingModeListening();
        }

        private void StartListening()
        {
            if (_mouseHook == null && _keyboardHook == null)
            {
                WpfMessageBox.Show((string)FindResource("ErrNoHooks"), (string)FindResource("ErrTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StopOtherListeningSessions("trigger");
            _isListening = true;
            UpdateRecordingFlag();
            _previousTriggerKey = TriggerKeyInput.Text;
            BtnListen.Content = FindResource("ListeningPrompt") ?? "Cancel";
            _isUpdatingHotkeyInput = true;
            TriggerKeyInput.Text = "";
            _isUpdatingHotkeyInput = false;
            TriggerKeyInput.IsEnabled = false;

            // Subscribe to mouse events
            if (_mouseHook != null)
            {
                _mouseHook.MouseEvent += OnMouseEventForListening;
            }
            
            // Subscribe to keyboard events
            if (_keyboardHook != null)
            {
                _keyboardHook.KeyboardEvent += OnKeyboardEventForListening;
            }
        }

        private void StopListening()
        {
            _isListening = false;
            BtnListen.Content = FindResource("BtnListen") ?? "Listen";
            TriggerKeyInput.IsEnabled = true;

            if (_mouseHook != null)
            {
                _mouseHook.MouseEvent -= OnMouseEventForListening;
            }

            if (_keyboardHook != null)
            {
                _keyboardHook.KeyboardEvent -= OnKeyboardEventForListening;
            }
            UpdateRecordingFlag();
        }

        private void StartReadingModeListening()
        {
            if (_mouseHook == null && _keyboardHook == null)
            {
                WpfMessageBox.Show((string)FindResource("ErrNoHooks"), (string)FindResource("ErrTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StopOtherListeningSessions("reading");
            _isReadingModeListening = true;
            UpdateRecordingFlag();
            _previousReadingModeHotkey = ReadingModeHotkeyInput.Text;
            BtnReadingModeListen.Content = FindResource("ListeningPrompt") ?? "Cancel";
            _isUpdatingHotkeyInput = true;
            ReadingModeHotkeyInput.Text = "";
            _isUpdatingHotkeyInput = false;
            ReadingModeHotkeyInput.IsEnabled = false;

            if (_mouseHook != null)
            {
                _mouseHook.MouseEvent += OnMouseEventForReadingModeListening;
            }

            if (_keyboardHook != null)
            {
                _keyboardHook.KeyboardEvent += OnKeyboardEventForReadingModeListening;
            }
        }

        private void StopReadingModeListening()
        {
            _isReadingModeListening = false;
            BtnReadingModeListen.Content = FindResource("BtnListen") ?? "Listen";
            ReadingModeHotkeyInput.IsEnabled = true;

            if (_mouseHook != null)
            {
                _mouseHook.MouseEvent -= OnMouseEventForReadingModeListening;
            }

            if (_keyboardHook != null)
            {
                _keyboardHook.KeyboardEvent -= OnKeyboardEventForReadingModeListening;
            }
            UpdateRecordingFlag();
        }

        private void BtnToggleHotkeyListen_Click(object sender, RoutedEventArgs e)
        {
            if (_isToggleHotkeyListening)
            {
                _isUpdatingHotkeyInput = true;
                ToggleHotkeyInput.Text = _previousToggleHotkey;
                _isUpdatingHotkeyInput = false;
                StopToggleHotkeyListening();
                return;
            }
            StartToggleHotkeyListening();
        }

        private void StartToggleHotkeyListening()
        {
            if (_mouseHook == null && _keyboardHook == null)
            {
                WpfMessageBox.Show((string)FindResource("ErrNoHooks"), (string)FindResource("ErrTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StopOtherListeningSessions("toggle");
            _isToggleHotkeyListening = true;
            UpdateRecordingFlag();
            _previousToggleHotkey = ToggleHotkeyInput.Text;
            BtnToggleHotkeyListen.Content = FindResource("ListeningPrompt") ?? "Cancel";
            _isUpdatingHotkeyInput = true;
            ToggleHotkeyInput.Text = "";
            _isUpdatingHotkeyInput = false;
            ToggleHotkeyInput.IsEnabled = false;

            if (_mouseHook != null)
                _mouseHook.MouseEvent += OnMouseEventForToggleHotkeyListening;

            if (_keyboardHook != null)
                _keyboardHook.KeyboardEvent += OnKeyboardEventForToggleHotkeyListening;
        }

        private void StopToggleHotkeyListening()
        {
            _isToggleHotkeyListening = false;
            BtnToggleHotkeyListen.Content = FindResource("BtnListen") ?? "Listen";
            ToggleHotkeyInput.IsEnabled = true;

            if (_mouseHook != null)
                _mouseHook.MouseEvent -= OnMouseEventForToggleHotkeyListening;

            if (_keyboardHook != null)
                _keyboardHook.KeyboardEvent -= OnKeyboardEventForToggleHotkeyListening;
            UpdateRecordingFlag();
        }

        private void OnKeyboardEventForToggleHotkeyListening(object? sender, KeyboardEventArgs e)
        {
            bool keyDown = e.Message == NativeMethods.WM_KEYDOWN || e.Message == NativeMethods.WM_SYSKEYDOWN;
            bool keyUp = e.Message == NativeMethods.WM_KEYUP || e.Message == NativeMethods.WM_SYSKEYUP;
            if (!keyDown && !keyUp) return;

            // Consume the whole keystroke (down + up) so recording never leaks keys to apps.
            e.Handled = true;
            if (!keyDown || IsModifierKey(e.VkCode)) return;

            if (e.VkCode == NativeMethods.VK_ESCAPE)
            {
                Dispatcher.InvokeAsync(() =>
                {
                    _isUpdatingHotkeyInput = true;
                    ToggleHotkeyInput.Text = _previousToggleHotkey;
                    _isUpdatingHotkeyInput = false;
                    StopToggleHotkeyListening();
                });
                return;
            }

            string? keyName = GetKeyName(e.VkCode);
            if (!string.IsNullOrEmpty(keyName))
            {
                string fullKeyName = BuildCombinedKeyName(keyName);
                Dispatcher.InvokeAsync(() =>
                {
                    _isUpdatingHotkeyInput = true;
                    ToggleHotkeyInput.Text = fullKeyName;
                    _isUpdatingHotkeyInput = false;
                    ConfigManager.Current.ToggleHotkey = fullKeyName;
                    ConfigManager.Save();
                    CheckHotkeyConflicts();
                    StopToggleHotkeyListening();
                });
            }
        }

        private void OnMouseEventForToggleHotkeyListening(object? sender, Core.MouseEventArgs e)
        {
            // Keep Left/Right clicks available so the user can click Cancel/other buttons.
            if (e.Message == NativeMethods.WM_LBUTTONDOWN || e.Message == NativeMethods.WM_LBUTTONUP ||
                e.Message == NativeMethods.WM_RBUTTONDOWN || e.Message == NativeMethods.WM_RBUTTONUP) return;
            e.Handled = true;

            string? keyName = GetMouseKeyName(e);
            if (!string.IsNullOrEmpty(keyName))
            {
                string fullKeyName = BuildCombinedKeyName(keyName);
                Dispatcher.InvokeAsync(() =>
                {
                    _isUpdatingHotkeyInput = true;
                    ToggleHotkeyInput.Text = fullKeyName;
                    _isUpdatingHotkeyInput = false;
                    ConfigManager.Current.ToggleHotkey = fullKeyName;
                    ConfigManager.Save();
                    CheckHotkeyConflicts();
                    StopToggleHotkeyListening();
                });
            }
        }

        private bool IsModifierKey(int vkCode)
        {
            return vkCode == NativeMethods.VK_CONTROL || vkCode == NativeMethods.VK_SHIFT ||
                   vkCode == NativeMethods.VK_MENU || vkCode == NativeMethods.VK_LCONTROL ||
                   vkCode == NativeMethods.VK_RCONTROL || vkCode == NativeMethods.VK_LSHIFT ||
                   vkCode == NativeMethods.VK_RSHIFT || vkCode == NativeMethods.VK_LMENU ||
                   vkCode == NativeMethods.VK_RMENU || vkCode == 0x5B || vkCode == 0x5C;
        }

        private string? GetMouseKeyName(Core.MouseEventArgs e)
        {
            switch (e.Message)
            {
                case NativeMethods.WM_LBUTTONDOWN:
                case NativeMethods.WM_RBUTTONDOWN:
                    return null;
                case NativeMethods.WM_MBUTTONDOWN:
                    return "MiddleMouse";
                case NativeMethods.WM_XBUTTONDOWN:
                    int xButton = e.MouseData;
                    if (xButton == 1) return "XButton1";
                    if (xButton == 2) return "XButton2";
                    break;
            }
            return null;
        }

        private void OnKeyboardEventForListening(object? sender, KeyboardEventArgs e)
        {
            bool keyDown = e.Message == NativeMethods.WM_KEYDOWN || e.Message == NativeMethods.WM_SYSKEYDOWN;
            bool keyUp = e.Message == NativeMethods.WM_KEYUP || e.Message == NativeMethods.WM_SYSKEYUP;
            if (!keyDown && !keyUp) return;

            e.Handled = true;
            if (!keyDown || IsModifierKey(e.VkCode)) return;

            if (e.VkCode == NativeMethods.VK_ESCAPE)
            {
                // Esc cancels capture and restores the previous binding — it never wipes it.
                Dispatcher.InvokeAsync(() =>
                {
                    _isUpdatingHotkeyInput = true;
                    TriggerKeyInput.Text = _previousTriggerKey;
                    _isUpdatingHotkeyInput = false;
                    StopListening();
                });
                return;
            }

            string? keyName = GetKeyName(e.VkCode);

            if (!string.IsNullOrEmpty(keyName))
            {
                string fullKeyName = BuildCombinedKeyName(keyName);
                Dispatcher.InvokeAsync(() =>
                {
                    _isUpdatingHotkeyInput = true;
                    TriggerKeyInput.Text = fullKeyName;
                    _isUpdatingHotkeyInput = false;
                    ConfigManager.Current.TriggerKey = fullKeyName;
                    ConfigManager.Save();
                    CheckHotkeyConflicts();
                    StopListening();
                });
            }
        }

        private string? GetKeyName(int vkCode) => KeyTokens.FromVirtualKey(vkCode);

        private void OnMouseEventForListening(object? sender, Core.MouseEventArgs e)
        {
            if (e.Message == NativeMethods.WM_LBUTTONDOWN || e.Message == NativeMethods.WM_LBUTTONUP ||
                e.Message == NativeMethods.WM_RBUTTONDOWN || e.Message == NativeMethods.WM_RBUTTONUP) return;
            e.Handled = true;

            string? keyName = GetMouseKeyName(e);
            if (!string.IsNullOrEmpty(keyName))
            {
                string fullKeyName = BuildCombinedKeyName(keyName);
                Dispatcher.InvokeAsync(() =>
                {
                    _isUpdatingHotkeyInput = true;
                    TriggerKeyInput.Text = fullKeyName;
                    _isUpdatingHotkeyInput = false;
                    ConfigManager.Current.TriggerKey = fullKeyName;
                    ConfigManager.Save();
                    CheckHotkeyConflicts();
                    StopListening();
                });
            }
        }

        private void OnKeyboardEventForReadingModeListening(object? sender, KeyboardEventArgs e)
        {
            bool keyDown = e.Message == NativeMethods.WM_KEYDOWN || e.Message == NativeMethods.WM_SYSKEYDOWN;
            bool keyUp = e.Message == NativeMethods.WM_KEYUP || e.Message == NativeMethods.WM_SYSKEYUP;
            if (!keyDown && !keyUp) return;

            e.Handled = true;
            if (!keyDown || IsModifierKey(e.VkCode)) return;

            if (e.VkCode == NativeMethods.VK_ESCAPE)
            {
                Dispatcher.InvokeAsync(() =>
                {
                    _isUpdatingHotkeyInput = true;
                    ReadingModeHotkeyInput.Text = _previousReadingModeHotkey;
                    _isUpdatingHotkeyInput = false;
                    StopReadingModeListening();
                });
                return;
            }

            string? keyName = GetKeyName(e.VkCode);

            if (!string.IsNullOrEmpty(keyName))
            {
                string fullKeyName = BuildCombinedKeyName(keyName);

                Dispatcher.InvokeAsync(() =>
                {
                    _isUpdatingHotkeyInput = true;
                    ReadingModeHotkeyInput.Text = fullKeyName;
                    _isUpdatingHotkeyInput = false;
                    ConfigManager.Current.ReadingModeHotkey = fullKeyName;
                    ConfigManager.Save();
                    CheckHotkeyConflicts();
                    StopReadingModeListening();
                });
            }
        }

        private void OnMouseEventForReadingModeListening(object? sender, Core.MouseEventArgs e)
        {
            if (e.Message == NativeMethods.WM_LBUTTONDOWN || e.Message == NativeMethods.WM_LBUTTONUP ||
                e.Message == NativeMethods.WM_RBUTTONDOWN || e.Message == NativeMethods.WM_RBUTTONUP) return;
            e.Handled = true;

            string? keyName = GetMouseKeyName(e);
            if (!string.IsNullOrEmpty(keyName))
            {
                string fullKeyName = BuildCombinedKeyName(keyName);

                Dispatcher.InvokeAsync(() =>
                {
                    _isUpdatingHotkeyInput = true;
                    ReadingModeHotkeyInput.Text = fullKeyName;
                    _isUpdatingHotkeyInput = false;
                    ConfigManager.Current.ReadingModeHotkey = fullKeyName;
                    ConfigManager.Save();
                    CheckHotkeyConflicts();
                    StopReadingModeListening();
                });
            }
        }

        private string BuildCombinedKeyName(string baseKey)
        {
            var modifiers = new System.Collections.Generic.List<string>();
            
            if (NativeMethods.IsCtrlPressed())
                modifiers.Add("Ctrl");
            if (NativeMethods.IsAltPressed())
                modifiers.Add("Alt");
            if (NativeMethods.IsShiftPressed())
                modifiers.Add("Shift");
            if (NativeMethods.IsWinPressed())
                modifiers.Add("Win");
            
            modifiers.Add(baseKey);
            return string.Join("+", modifiers);
        }

        private void LanguageCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            if (LanguageCombo == null) return;

            if (LanguageCombo.SelectedItem is ComboBoxItem item && item.Tag is string langCode)
            {
                LanguageManager.SetLanguage(langCode);
                ConfigManager.Current.Language = langCode;
                ConfigManager.Save();
            }
        }

        private void PerformanceModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            if (PerformanceModeCombo == null) return;

            if (PerformanceModeCombo.SelectedItem is ComboBoxItem item && item.Tag is string modeStr)
            {
                if (Enum.TryParse<PerformanceMode>(modeStr, out var mode))
                {
                    ConfigManager.Current.PerformanceMode = mode;
                    int tickRate = PerformanceTuning.GetTickRate(mode);
                    ConfigManager.Current.TickRate = tickRate;
                    if (_engine != null) _engine.TickRate = tickRate;
                    ConfigManager.Save();
                    UpdatePerformanceHintText();
                }
            }
        }

        private void BrowseIcon_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|All files (*.*)|*.*",
                Title = FindResource("DlgSelectIcon") as string ?? "Select Custom Icon"
            };

            if (dialog.ShowDialog() == true)
            {
                string path = dialog.FileName;
                ConfigManager.Current.CustomIconPath = path;
                ConfigManager.Save();
                CustomIconPathInput.Text = path;
            }
        }

        private void ClearIcon_Click(object sender, RoutedEventArgs e)
        {
            ConfigManager.Current.CustomIconPath = "";
            ConfigManager.Save();
            CustomIconPathInput.Text = "";
        }

        private void IconSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            int size = (int)e.NewValue;
            ConfigManager.Current.IconSize = size;
            if (IconSizeValueText != null) IconSizeValueText.Text = $"{size}px";
            ConfigManager.DebouncedSave();
        }

        private void AdvancedSettingsToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            bool showAdvanced = AdvancedSettingsToggle.IsOn;
            ConfigManager.Current.ShowAdvancedSettings = showAdvanced;
            UpdateAdvancedParamsVisibility();
            ConfigManager.Save();
        }

        private void UpdateAdvancedParamsVisibility()
        {
            bool showAdvanced = AdvancedSettingsToggle.IsOn;
            if (AdvancedParamsCard != null)
            {
                AdvancedParamsCard.Visibility = showAdvanced ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            if (_engine != null)
            {
                _engine.Sensitivity = (float)e.NewValue;
                if (SpeedValueText != null) SpeedValueText.Text = $"{_engine.Sensitivity:F1}x";
                
                ConfigManager.Current.Sensitivity = _engine.Sensitivity;
                ConfigManager.DebouncedSave();
            }
        }
        
        private void IndependentSensitivityToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            bool useIndependent = IndependentSensitivityToggle.IsOn;
            ConfigManager.Current.UseIndependentSensitivity = useIndependent;
            if (_engine != null) _engine.UseIndependentSensitivity = useIndependent;
            UpdateSensitivityPanelVisibility();
            ConfigManager.Save();
        }
        
        private void UpdateSensitivityPanelVisibility()
        {
            bool useIndependent = IndependentSensitivityToggle.IsOn;
            UnifiedSensitivityPanel.Visibility = useIndependent ? Visibility.Collapsed : Visibility.Visible;
            SpeedSlider.Visibility = useIndependent ? Visibility.Collapsed : Visibility.Visible;
            IndependentSensitivityPanel.Visibility = useIndependent ? Visibility.Visible : Visibility.Collapsed;
        }

        private void IndependentDeadzoneToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            bool useIndependent = IndependentDeadzoneToggle.IsOn;
            ConfigManager.Current.UseIndependentDeadzone = useIndependent;
            if (_engine != null) _engine.UseIndependentDeadzone = useIndependent;
            UpdateDeadzonePanelVisibility();
            ConfigManager.Save();
        }

        private void UpdateDeadzonePanelVisibility()
        {
            bool useIndependent = IndependentDeadzoneToggle.IsOn;
            UnifiedDeadzonePanel.Visibility = useIndependent ? Visibility.Collapsed : Visibility.Visible;
            IndependentDeadzonePanel.Visibility = useIndependent ? Visibility.Visible : Visibility.Collapsed;
        }

        private void VerticalDeadzoneSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            int value = (int)e.NewValue;
            ConfigManager.Current.DeadzoneVertical = value;
            if (_engine != null) _engine.DeadzoneVertical = value;
            if (VerticalDeadzoneValueText != null) VerticalDeadzoneValueText.Text = $"{value}px";
            ConfigManager.DebouncedSave();
        }

        private void HorizontalDeadzoneSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            int value = (int)e.NewValue;
            ConfigManager.Current.DeadzoneHorizontal = value;
            if (_engine != null) _engine.DeadzoneHorizontal = value;
            if (HorizontalDeadzoneValueText != null) HorizontalDeadzoneValueText.Text = $"{value}px";
            ConfigManager.DebouncedSave();
        }
        
        private void VerticalSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            float value = (float)e.NewValue;
            ConfigManager.Current.SensitivityVertical = value;
            if (_engine != null) _engine.SensitivityVertical = value;
            if (VerticalSpeedValueText != null) VerticalSpeedValueText.Text = $"{value:F1}x";
            ConfigManager.DebouncedSave();
        }
        
        private void HorizontalSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            float value = (float)e.NewValue;
            ConfigManager.Current.SensitivityHorizontal = value;
            if (_engine != null) _engine.SensitivityHorizontal = value;
            if (HorizontalSpeedValueText != null) HorizontalSpeedValueText.Text = $"{value:F1}x";
            ConfigManager.DebouncedSave();
        }
        
        private void ReadingSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            float value = (float)e.NewValue;
            ConfigManager.Current.ReadingModeSpeed = value;
            if (_engine != null) _engine.ReadingModeSpeed = value;
            if (ReadingSpeedValueText != null) ReadingSpeedValueText.Text = $"{(int)value} px/s";
            ConfigManager.DebouncedSave();
        }
        
        private void ReadingMaxSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            float value = (float)e.NewValue;
            ConfigManager.Current.ReadingModeMaxSpeed = value;
            if (_engine != null) _engine.ReadingModeMaxSpeed = value;
            if (ReadingMaxSpeedValueText != null) ReadingMaxSpeedValueText.Text = $"{(int)value} px/s";
            // Keep the initial reading speed inside the new limit; otherwise config and
            // the slider could keep showing a value the engine silently clamps at start.
            if (ConfigManager.Current.ReadingModeSpeed > value)
            {
                ConfigManager.Current.ReadingModeSpeed = value;
                if (_engine != null) _engine.ReadingModeSpeed = value;
                if (ReadingSpeedSlider != null && Math.Abs(ReadingSpeedSlider.Value - value) > 0.01)
                    ReadingSpeedSlider.Value = value;
                if (ReadingSpeedValueText != null) ReadingSpeedValueText.Text = $"{(int)value} px/s";
            }
            ConfigManager.DebouncedSave();
        }

        private void ReadingStepSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            float value = (float)e.NewValue;
            ConfigManager.Current.ReadingModeSpeedStep = value;
            if (ReadingStepValueText != null) ReadingStepValueText.Text = $"{(int)value} px/s";
            ConfigManager.DebouncedSave();
        }

        private void FullscreenDisableToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            ConfigManager.Current.DisableInFullscreen = e.NewValue;
            ConfigManager.Save();
        }

        /// <summary>"松手即停" only applies to Hold mode, so its row is shown under 按住拖拽 only.</summary>
        private void UpdateTriggerModePanels()
        {
            StopOnReleasePanel.Visibility = ConfigManager.Current.TriggerMode == "Hold"
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void StopOnReleaseToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            ConfigManager.Current.StopOnRelease = e.NewValue;
            ConfigManager.Save();
        }

        private void InvertVerticalToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            ConfigManager.Current.InvertVerticalScroll = e.NewValue;
            if (_engine != null) _engine.InvertVerticalScroll = e.NewValue;
            ConfigManager.Save();
        }

        private void InvertHorizontalToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            ConfigManager.Current.InvertHorizontalScroll = e.NewValue;
            if (_engine != null) _engine.InvertHorizontalScroll = e.NewValue;
            ConfigManager.Save();
        }

        private void SmoothWheelToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            ConfigManager.Current.SmoothWheelEnabled = e.NewValue;
            SmoothWheelPanel.Visibility = e.NewValue ? Visibility.Visible : Visibility.Collapsed;
            ConfigManager.Save();
        }

        private void SmoothWheelSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            int value = (int)e.NewValue;
            ConfigManager.Current.SmoothWheelDuration = value;
            if (_engine != null) _engine.SmoothWheelDuration = value;
            if (SmoothWheelDurationValueText != null) SmoothWheelDurationValueText.Text = $"{value}ms";
            ConfigManager.DebouncedSave();
        }
        
        private void AccelerationCurveCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            if (AccelerationCurveCombo == null) return;
            
            if (AccelerationCurveCombo.SelectedItem is ComboBoxItem item && item.Tag is string curveStr)
            {
                if (Enum.TryParse<AccelerationCurveType>(curveStr, out var curveType))
                {
                    ConfigManager.Current.AccelerationCurve = curveType;
                    if (_engine != null) _engine.CurveType = curveType;
                    
                    if (CurveEditorControl != null)
                    {
                        CurveEditorControl.CurveType = curveType;
                        CurveEditorControl.CurvePoints = new List<CustomCurvePoint>(ConfigManager.Current.CustomCurvePoints);
                        CurveEditorControl.Config = ConfigManager.Current;
                    }

                    if (CurvePreviewControl != null)
                    {
                        CurvePreviewControl.CurveType = curveType;
                        CurvePreviewControl.CustomPoints = ConfigManager.Current.CustomCurvePoints;
                    }

                    UpdateCurveParamsVisibility();
                    UpdateCurveProbe();
                    ConfigManager.Save();
                }
            }
        }
        
        private void UpdateCurveParamsVisibility()
        {
            var curveType = ConfigManager.Current.AccelerationCurve;
            ExponentialParamsPanel.Visibility = curveType == AccelerationCurveType.Exponential ? Visibility.Visible : Visibility.Collapsed;
            LogarithmicParamsPanel.Visibility = curveType == AccelerationCurveType.Logarithmic ? Visibility.Visible : Visibility.Collapsed;
            SigmoidParamsPanel.Visibility = curveType == AccelerationCurveType.Sigmoid ? Visibility.Visible : Visibility.Collapsed;
            CustomCurvePanel.Visibility = curveType == AccelerationCurveType.Custom ? Visibility.Visible : Visibility.Collapsed;

            // Custom curve mode has its own interactive CurveEditor, hide the preview
            if (CurvePreviewControl != null)
            {
                CurvePreviewControl.Visibility = curveType == AccelerationCurveType.Custom ? Visibility.Collapsed : Visibility.Visible;
            }
        }
        
        private void ExponentSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue;
            ConfigManager.Current.AccelerationExponent = value;
            if (ExponentValueText != null) ExponentValueText.Text = $"{value:F1}";
            if (CurvePreviewControl != null) CurvePreviewControl.Exponent = value;
            UpdateCurveProbe();
            ConfigManager.DebouncedSave();
        }

        private void LogBaseSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue;
            ConfigManager.Current.AccelerationLogBase = value;
            if (LogBaseValueText != null) LogBaseValueText.Text = $"{value:F1}";
            if (CurvePreviewControl != null) CurvePreviewControl.LogBase = value;
            UpdateCurveProbe();
            ConfigManager.DebouncedSave();
        }

        private void SigmoidMidpointSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue;
            ConfigManager.Current.SigmoidMidpoint = value;
            if (SigmoidMidpointValueText != null) SigmoidMidpointValueText.Text = $"{value:F2}";
            if (CurvePreviewControl != null) CurvePreviewControl.SigmoidMidpoint = value;
            UpdateCurveProbe();
            ConfigManager.DebouncedSave();
        }

        private void SigmoidSteepnessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue;
            ConfigManager.Current.SigmoidSteepness = value;
            if (SigmoidSteepnessValueText != null) SigmoidSteepnessValueText.Text = $"{value:F1}";
            if (CurvePreviewControl != null) CurvePreviewControl.SigmoidSteepness = value;
            UpdateCurveProbe();
            ConfigManager.DebouncedSave();
        }

        private void CurveEditorControl_CurveChanged(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            if (CurveEditorControl?.CurvePoints != null)
            {
                ConfigManager.Current.CustomCurvePoints = CurveEditorControl.CurvePoints;
                if (CurvePreviewControl != null) CurvePreviewControl.CustomPoints = CurveEditorControl.CurvePoints;
                UpdateCurveProbe();
                ConfigManager.DebouncedSave();
            }
        }
        
        private void ResetCurve_Click(object sender, RoutedEventArgs e)
        {
            CurveEditorControl?.ResetToDefault();
        }

        private void CurveShapePreset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string key) return;
            var points = key switch
            {
                "Soft" => new List<CustomCurvePoint>
                {
                    new(0.0, 0.0), new(0.25, 0.08), new(0.5, 0.38), new(0.75, 0.78), new(1.0, 1.0)
                },
                "Fast" => new List<CustomCurvePoint>
                {
                    new(0.0, 0.0), new(0.15, 0.35), new(0.35, 0.68), new(0.6, 0.88), new(1.0, 1.0)
                },
                "Precise" => new List<CustomCurvePoint>
                {
                    new(0.0, 0.0), new(0.3, 0.08), new(0.6, 0.28), new(0.85, 0.68), new(1.0, 1.0)
                },
                _ => new AppConfig().CustomCurvePoints
            };

            ConfigManager.Current.CustomCurvePoints = points;
            if (CurveEditorControl != null)
            {
                CurveEditorControl.CurveType = AccelerationCurveType.Custom;
                CurveEditorControl.CurvePoints = new List<CustomCurvePoint>(ConfigManager.Current.CustomCurvePoints);
                CurveEditorControl.Config = ConfigManager.Current;
            }
            if (CurvePreviewControl != null)
                CurvePreviewControl.CustomPoints = ConfigManager.Current.CustomCurvePoints;

            UpdateCurveProbe();
            ConfigManager.Save();
        }

        private void UpdateCurveProbe(double x = 0.5, double? output = null)
        {
            if (CurveProbeText == null) return;
            var config = ConfigManager.Current;
            double input = Math.Clamp(x, 0.0, 1.0);
            double value = output ?? AccelerationCurve.ApplyCurve(input, config.AccelerationCurve, config);
            string format = L("CurveProbeFormat", "{0:P0} 位移 → {1:P0} 速度输出");
            CurveProbeText.Text = string.Format(format, input, Math.Clamp(value, 0.0, 1.0));
        }

        private void FeelPreset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string key) return;
            if (!Enum.TryParse<FeelPreset>(key, out var preset)) return;

            _isInitializing = true;
            try
            {
                FeelPresetCatalog.Apply(ConfigManager.Current, preset);
                if (_engine != null) _engine.ApplyConfig(ConfigManager.Current);
                ApplyConfigToControls();
                RefreshCurveControls();
            }
            finally
            {
                _isInitializing = false;
            }
            ConfigManager.Save();

            string presetName = L("Feel" + preset, preset.ToString());
            string format = L("FeelPresetAppliedFormat", "已应用「{0}」手感预设，可继续微调。");
            if (FeelPresetStatusText != null)
                FeelPresetStatusText.Text = string.Format(format, presetName);
        }
        
        private void FrictionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue;
            ConfigManager.Current.Friction = value;
            if (_engine != null) _engine.Friction = value;
            if (FrictionValueText != null) FrictionValueText.Text = $"{value:F1}";
            ConfigManager.DebouncedSave();
        }
        
        private void InertiaSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue;
            ConfigManager.Current.InertiaMultiplier = value;
            if (_engine != null) _engine.InertiaMultiplier = value;
            if (InertiaValueText != null) InertiaValueText.Text = $"{value:F1}x";
            ConfigManager.DebouncedSave();
        }
        
        private void ResponseTimeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue / 1000.0;
            ConfigManager.Current.ResponseTime = value;
            if (_engine != null) _engine.ResponseTime = value;
            if (ResponseTimeValueText != null) ResponseTimeValueText.Text = $"{(int)e.NewValue}ms";
            ConfigManager.DebouncedSave();
        }
        
        private void AxisLockSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue;
            ConfigManager.Current.AxisLockRatio = value;
            if (_engine != null) _engine.AxisLockRatio = value;
            if (AxisLockValueText != null) AxisLockValueText.Text = $"{value:F1}";
            ConfigManager.DebouncedSave();
        }
        
        private void SoftStartSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            int value = (int)e.NewValue;
            ConfigManager.Current.SoftStartRange = value;
            if (_engine != null) _engine.SoftStartRange = value;
            if (SoftStartValueText != null) SoftStartValueText.Text = $"{value}px";
            ConfigManager.DebouncedSave();
        }

        private void MaxScrollSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue;
            ConfigManager.Current.MaxScrollSpeed = value;
            if (_engine != null) _engine.MaxScrollSpeed = value;
            if (MaxScrollSpeedValueText != null) MaxScrollSpeedValueText.Text = $"{(int)value} px/s";
            ConfigManager.DebouncedSave();
        }

        private void MinStepSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            int value = (int)e.NewValue;
            ConfigManager.Current.MinStep = value;
            if (_engine != null) _engine.MinStep = value;
            if (MinStepValueText != null) MinStepValueText.Text = $"{value} px";
            ConfigManager.DebouncedSave();
        }

        private void BreakSpeedLimitToggle_IsOnChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
        {
            if (_isInitializing) return;
            ConfigManager.Current.BreakSpeedLimit = e.NewValue;
            if (_engine != null) _engine.BreakSpeedLimit = e.NewValue;
            if (e.NewValue)
            {
                BreakSpeedLimitPanel.Visibility = Visibility.Visible;
                MaxScrollSpeedSlider.Maximum = BreakSpeedMaxSlider.Value;
                var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
                BreakSpeedLimitPanel.BeginAnimation(OpacityProperty, anim);
            }
            else
            {
                BreakSpeedLimitPanel.Visibility = Visibility.Collapsed;
                MaxScrollSpeedSlider.Maximum = 2000;
                if (MaxScrollSpeedSlider.Value > 2000)
                    MaxScrollSpeedSlider.Value = 2000;
            }
            ConfigManager.Save();
        }

        private void BreakSpeedMaxSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            double value = e.NewValue;
            ConfigManager.Current.BreakSpeedLimitMax = value;
            if (_engine != null) _engine.BreakSpeedLimitMax = value;
            if (BreakSpeedMaxValueText != null) BreakSpeedMaxValueText.Text = $"{(int)value} px/s";
            if (BreakSpeedLimitToggle.IsOn && MaxScrollSpeedSlider != null)
            {
                MaxScrollSpeedSlider.Maximum = value;
            }
            ConfigManager.DebouncedSave();
        }

        private void ResetAllDefaults_Click(object sender, RoutedEventArgs e)
        {
            var result = WpfMessageBox.Show(
                (string)FindResource("ConfirmResetMessage"),
                (string)FindResource("ConfirmResetTitle"),
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            var d = ConfigManager.Defaults;
            // Updating sliders and toggles fires their handlers; suppress the redundant
            // per-control saves so the reset is applied once, atomically.
            _isInitializing = true;
            try
            {
                ConfigManager.Current.Friction = d.Friction;
                ConfigManager.Current.InertiaMultiplier = d.InertiaMultiplier;
                ConfigManager.Current.ResponseTime = d.ResponseTime;
                ConfigManager.Current.AxisLockRatio = d.AxisLockRatio;
                ConfigManager.Current.SoftStartRange = d.SoftStartRange;
                ConfigManager.Current.MaxScrollSpeed = d.MaxScrollSpeed;
                ConfigManager.Current.MinStep = d.MinStep;
                ConfigManager.Current.BreakSpeedLimit = d.BreakSpeedLimit;
                ConfigManager.Current.BreakSpeedLimitMax = d.BreakSpeedLimitMax;
                ConfigManager.Current.MiddleClickDelay = d.MiddleClickDelay;
                ConfigManager.Current.DelayStartEnabled = d.DelayStartEnabled;

                MaxScrollSpeedSlider.Maximum = d.BreakSpeedLimit ? d.BreakSpeedLimitMax : 2000;
                FrictionSlider.Value = d.Friction;
                InertiaSlider.Value = d.InertiaMultiplier;
                ResponseTimeSlider.Value = d.ResponseTime * 1000;
                AxisLockSlider.Value = d.AxisLockRatio;
                SoftStartSlider.Value = d.SoftStartRange;
                MaxScrollSpeedSlider.Value = d.MaxScrollSpeed;
                MinStepSlider.Value = d.MinStep;
                BreakSpeedLimitToggle.IsOn = d.BreakSpeedLimit;
                BreakSpeedMaxSlider.Value = d.BreakSpeedLimitMax;
                MiddleClickDelaySlider.Value = d.MiddleClickDelay;
                DelayStartToggle.IsOn = d.DelayStartEnabled;
                BreakSpeedLimitPanel.Visibility = d.BreakSpeedLimit ? Visibility.Visible : Visibility.Collapsed;
                DelaySliderPanel.Visibility = d.DelayStartEnabled ? Visibility.Visible : Visibility.Collapsed;
                RefreshSettingReadouts();
            }
            finally
            {
                _isInitializing = false;
            }
            ConfigManager.Save();

            if (_engine != null) _engine.ApplyConfig(ConfigManager.Current);
        }

        private void DeadzoneSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            if (_engine != null)
            {
                _engine.Deadzone = (int)e.NewValue;
                if (DeadzoneValueText != null) DeadzoneValueText.Text = $"{_engine.Deadzone}px";

                ConfigManager.Current.Deadzone = _engine.Deadzone;
                ConfigManager.DebouncedSave();
            }
        }

        private string FormatUpdateError(UpdateManager.UpdateCheckResult result)
        {
            string key = result.Failure switch
            {
                UpdateManager.UpdateFailure.Forbidden => "UpdateErrorForbidden",
                UpdateManager.UpdateFailure.RateLimited => "UpdateErrorRateLimited",
                UpdateManager.UpdateFailure.InvalidResponse => "UpdateErrorInvalidResponse",
                UpdateManager.UpdateFailure.Draft => "UpdateErrorDraft",
                UpdateManager.UpdateFailure.InvalidTag => "UpdateErrorInvalidTag",
                UpdateManager.UpdateFailure.Canceled => "UpdateErrorCanceled",
                UpdateManager.UpdateFailure.Timeout => "UpdateErrorTimeout",
                UpdateManager.UpdateFailure.RequestFailed => "UpdateErrorFailure",
                _ => "UpdateFailed"
            };
            string template = FindResource(key) as string ?? FindResource("UpdateFailed") as string ?? "Failed to check for updates:";
            if (result.Failure == UpdateManager.UpdateFailure.InvalidTag) return string.Format(template, result.LatestTag);
            if (result.Failure == UpdateManager.UpdateFailure.RequestFailed) return string.Format(template, result.ErrorDetail);
            return template;
        }

        private async void CheckUpdate_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn != null) btn.IsEnabled = false;

            try
            {
                var r = await UpdateManager.CheckForUpdatesAsync();

                string errTitle = FindResource("ErrorTitle") as string ?? "Error";
                string checkTitle = FindResource("UpdateCheckTitle") as string ?? "Check for Updates";

                if (r.Failure != UpdateManager.UpdateFailure.None)
                {
                    WpfMessageBox.Show(FormatUpdateError(r), errTitle, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                ConfigManager.Current.LastUpdateCheckTicks = DateTime.UtcNow.Ticks;
                ConfigManager.Current.LatestAvailableUpdateTag = r.HasUpdate ? r.LatestTag : "";
                ConfigManager.Save();

                _latestUpdateResult = r.HasUpdate ? r : null;
                ShowUpdateBadgeIfKnown();

                if (r.HasUpdate)
                {
                    var updateDialog = new UpdateWindow(r) { Owner = this };
                    updateDialog.ShowDialog();
                    switch (updateDialog.Outcome)
                    {
                        case UpdateDialogOutcome.UpdateReady when updateDialog.StagedUpdate is StagedUpdate staged:
                            // The dialog already downloaded, verified and staged the package.
                            if (System.Windows.Application.Current is FlowWheel.App app)
                            {
                                app.ApplyStagedUpdateAndRestart(staged);
                            }
                            else
                            {
                                UrlHelper.OpenExternal(
                                    !string.IsNullOrWhiteSpace(r.AssetDownloadUrl) ? r.AssetDownloadUrl : r.ReleasePageUrl,
                                    httpsOnly: true);
                            }
                            break;
                        case UpdateDialogOutcome.OpenReleasePage:
                            UrlHelper.OpenExternal(r.ReleasePageUrl, httpsOnly: true);
                            break;
                        case UpdateDialogOutcome.Skipped:
                            // "不更新": stay quiet for this tag until a newer release appears.
                            ConfigManager.Current.SkippedUpdateTag = r.LatestTag;
                            ConfigManager.Current.LatestAvailableUpdateTag = "";
                            ConfigManager.Save();
                            _latestUpdateResult = null;
                            ShowUpdateBadgeIfKnown();
                            break;
                    }
                }
                else
                {
                    WpfMessageBox.Show(
                        FindResource("UpdateUpToDate") as string ?? "You are using the latest version.",
                        checkTitle, MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                string errTitle = FindResource("ErrorTitle") as string ?? "Error";
                WpfMessageBox.Show($"{(FindResource("UpdateFailed") as string ?? "Failed to check for updates:")} {ex.Message}", errTitle, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (btn != null) btn.IsEnabled = true;
            }
        }

        private string _lastDiagnosticsText = "";

        /// <summary>Shows " Beta" only when the build carries a pre-release suffix such as 1.9.3-beta.1.</summary>
        private static string GetBetaSuffix()
        {
            var info = typeof(SettingsWindow).Assembly
                .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            return info != null && info.Contains("-beta", StringComparison.OrdinalIgnoreCase) ? " Beta" : "";
        }

        private string L(string key, string fallback) => FindResource(key) as string ?? fallback;

        private void ShowConfigStatus(string message, bool isError)
        {
            if (ConfigStatusText == null) return;
            ConfigStatusText.Text = message;
            ConfigStatusText.Foreground = (Brush)FindResource(isError ? "Brush.Danger" : "Brush.Accent");
            ConfigStatusText.Visibility = Visibility.Visible;
        }

        private void ExportConfig_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "FlowWheel config (*.json)|*.json|All files (*.*)|*.*",
                FileName = $"FlowWheel-config-{DateTime.Now:yyyyMMdd-HHmm}.json",
                Title = L("BtnExportConfig", "Export config")
            };
            if (dialog.ShowDialog() != true) return;

            if (ConfigManager.ExportTo(dialog.FileName, out string error))
            {
                ShowConfigStatus(string.Format(L("ConfigExportSuccess", "Exported to: {0}"), dialog.FileName), false);
            }
            else
            {
                string message = string.Format(L("ConfigExportFailed", "Export failed: {0}"), error);
                ShowConfigStatus(message, true);
                WpfMessageBox.Show(message, L("ErrorTitle", "Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ImportConfig_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "FlowWheel config (*.json)|*.json|All files (*.*)|*.*",
                Title = L("ConfigImportTitle", "Import configuration"),
                CheckFileExists = true
            };
            if (dialog.ShowDialog() != true) return;

            if (ConfigManager.ImportFrom(dialog.FileName, out string error))
            {
                ApplyConfigToUiAndEngine();
                ShowConfigStatus(L("ConfigImportSuccess", "Settings imported and applied."), false);
            }
            else
            {
                string message = string.Format(L("ConfigImportFailed", "Import failed: {0}"), error);
                ShowConfigStatus(message, true);
                WpfMessageBox.Show(message, L("ErrorTitle", "Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ResetEverything_Click(object sender, RoutedEventArgs e)
        {
            if (WpfMessageBox.Show(
                    L("ConfigResetConfirmMessage", "Reset all settings to defaults?"),
                    L("ConfigResetConfirmTitle", "Reset all settings"),
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            if (ConfigManager.ResetAllToDefaults(out string error))
            {
                ApplyConfigToUiAndEngine();
                ShowConfigStatus(L("ConfigResetSuccess", "All settings restored to defaults."), false);
            }
            else
            {
                string message = string.Format(L("ConfigResetFailed", "Reset failed: {0}"), error);
                ShowConfigStatus(message, true);
                WpfMessageBox.Show(message, L("ErrorTitle", "Error"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OpenConfigFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = ConfigManager.ConfigDirectory,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                ShowConfigStatus(ex.Message, true);
            }
        }

        /// <summary>Re-applies an imported/reset config to every control and to the running engine.</summary>
        private void ApplyConfigToUiAndEngine()
        {
            _isInitializing = true;
            try
            {
                var c = ConfigManager.Current;
                LanguageManager.SetLanguage(c.Language);

                bool dark = c.FollowSystemTheme ? ThemeManager.IsSystemDarkMode() : c.IsDarkMode;
                ThemeManager.ApplyTheme(dark);
                _isDarkMode = dark;
                ThemeManager.SetWindowFrameTheme(this, dark);
                DarkModeToggle.IsOn = dark;
                ApplyBackdrop();

                ApplyConfigToControls();
                RefreshCurveControls();
                UpdateLocalizedTexts();
                UpdateSensitivityPanelVisibility();
                UpdateCurveParamsVisibility();
                UpdateAdvancedParamsVisibility();
                UpdateDelayStatusText();
                UpdateTrayStatusText();
                UpdatePerformanceHintText();

                if (_engine != null)
                {
                    _engine.ApplyConfig(c);
                    _engine.TickRate = PerformanceTuning.GetTickRate(c.PerformanceMode);
                    _engine.IsSyncEnabled = c.IsSyncScrollEnabled;
                }
                if (_manager != null) _manager.IsEnabled = c.IsEnabled;
                try { SetStartup(c.StartupEnabled); } catch { }
            }
            finally
            {
                _isInitializing = false;
            }
            RefreshDiagnostics();
        }

        private void RefreshDiagnostics_Click(object sender, RoutedEventArgs e) => RefreshDiagnostics();

        private void RefreshDiagnostics()
        {
            if (DiagAppText == null) return;
            var c = ConfigManager.Current;

            DiagAppText.Text = L(c.IsEnabled ? "DiagAppRunning" : "DiagAppPaused",
                c.IsEnabled ? "Auto-scroll enabled" : "Auto-scroll paused");

            bool mouseOk = _mouseHook?.IsHookInstalled == true;
            bool keyboardOk = _keyboardHook?.IsHookInstalled == true;
            string ok = L("DiagHookOk", "OK");
            string missing = L("DiagHookMissing", "not ready");
            DiagHooksText.Text = mouseOk && keyboardOk
                ? L("DiagHooksOk", "Mouse hook OK · Keyboard hook OK")
                : string.Format(L("DiagHooksPartial", "Mouse hook {0} · Keyboard hook {1}"),
                    mouseOk ? ok : missing, keyboardOk ? ok : missing);

            bool admin = PrivilegeHelper.IsRunningAsAdmin();
            DiagAdminText.Text = admin
                ? L("DiagAdminYes", "Yes — can control elevated windows")
                : L("DiagAdminNo", "No — restart as administrator to control elevated windows");

            string key = string.IsNullOrWhiteSpace(c.TriggerKey) ? "—" : c.TriggerKey;
            string mode = c.TriggerMode == "Hold"
                ? L("RadioHoldDrag", c.TriggerMode) + (c.StopOnRelease ? " · " + L("LabelStopOnRelease", "Stop on release") : "")
                : L("RadioClickToggle", c.TriggerMode);
            DiagTriggerText.Text = $"{key} · {mode}";

            string perfName = c.PerformanceMode switch
            {
                PerformanceMode.PowerSaver => L("PerfPowerSaver", "Power Saver"),
                PerformanceMode.HighPerformance => L("PerfHighPerf", "High Performance"),
                _ => L("PerfBalanced", "Balanced")
            };
            int tickRate = PerformanceTuning.GetTickRate(c.PerformanceMode);
            int overlayCap = PerformanceTuning.GetOverlayFpsCap(c.PerformanceMode);
            string overlay = overlayCap > 0
                ? $"{overlayCap} fps"
                : L("PerfOverlayUncapped", "display refresh rate");
            DiagPerfText.Text = string.Format(L("DiagPerfFormat", "{0} · scroll pump {1} Hz · overlay cap {2}"),
                perfName, tickRate, overlay);

            DiagConfigPathText.Text = ConfigManager.ConfigFilePath;

            var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            string versionText = version == null ? "" : $"{version.Major}.{version.Minor}.{version.Build}{GetBetaSuffix()}";
            _lastDiagnosticsText = string.Join(Environment.NewLine,
                $"FlowWheel {versionText}",
                $"{L("DiagLabelApp", "Status")}: {DiagAppText.Text}",
                $"{L("DiagLabelHooks", "Input hooks")}: {(mouseOk ? ok : missing)} / {(keyboardOk ? ok : missing)}",
                $"{L("DiagLabelAdmin", "Elevation")}: {DiagAdminText.Text}",
                $"{L("DiagLabelTrigger", "Trigger")}: {DiagTriggerText.Text}",
                $"{L("DiagLabelPerf", "Performance")}: {DiagPerfText.Text}",
                $"{L("DiagLabelConfig", "Config file")}: {DiagConfigPathText.Text}");
        }

        private void CopyDiagnostics_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                RefreshDiagnostics();
                System.Windows.Clipboard.SetText(_lastDiagnosticsText);
                ShowConfigStatus(L("DiagCopied", "Diagnostics copied to clipboard."), false);
            }
            catch (Exception ex)
            {
                ShowConfigStatus(ex.Message, true);
            }
        }

        private void OpenGitHub_Click(object sender, RoutedEventArgs e)
        {
            UrlHelper.OpenExternal("https://github.com/humanfirework/FlowWheel", httpsOnly: true);
        }

        private void OpenLicense_Click(object sender, RoutedEventArgs e)
        {
            UrlHelper.OpenExternal("https://github.com/humanfirework/FlowWheel/blob/main/LICENSE", httpsOnly: true);
        }

        private void QrBorder_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (sender is Border border)
            {
                var blur = border.Effect as BlurEffect;
                var scale = border.RenderTransform as ScaleTransform;
                if (blur != null)
                {
                    var blurAnim = new DoubleAnimation(15, 0, TimeSpan.FromMilliseconds(300))
                    {
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    blur.BeginAnimation(BlurEffect.RadiusProperty, blurAnim);
                }
                if (scale != null)
                {
                    var scaleAnim = new DoubleAnimation(1, 1.08, TimeSpan.FromMilliseconds(300))
                    {
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
                }
            }
        }

        private void QrBorder_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (sender is Border border)
            {
                var blur = border.Effect as BlurEffect;
                var scale = border.RenderTransform as ScaleTransform;
                if (blur != null)
                {
                    var blurAnim = new DoubleAnimation(0, 15, TimeSpan.FromMilliseconds(300))
                    {
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    blur.BeginAnimation(BlurEffect.RadiusProperty, blurAnim);
                }
                if (scale != null)
                {
                    var scaleAnim = new DoubleAnimation(1.08, 1, TimeSpan.FromMilliseconds(300))
                    {
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
                }
            }
        }

        private void RefreshCurveControls()
        {
            if (CurveEditorControl != null)
            {
                CurveEditorControl.CurveType = ConfigManager.Current.AccelerationCurve;
                CurveEditorControl.CurvePoints = new List<CustomCurvePoint>(ConfigManager.Current.CustomCurvePoints);
                CurveEditorControl.Config = ConfigManager.Current;
                CurveEditorControl.InvalidateVisual();
            }

            if (CurvePreviewControl != null)
            {
                CurvePreviewControl.CurveType = ConfigManager.Current.AccelerationCurve;
                CurvePreviewControl.CustomPoints = ConfigManager.Current.CustomCurvePoints;
                CurvePreviewControl.Exponent = ConfigManager.Current.AccelerationExponent;
                CurvePreviewControl.LogBase = ConfigManager.Current.AccelerationLogBase;
                CurvePreviewControl.SigmoidMidpoint = ConfigManager.Current.SigmoidMidpoint;
                CurvePreviewControl.SigmoidSteepness = ConfigManager.Current.SigmoidSteepness;
                CurvePreviewControl.InvalidateVisual();
            }
            UpdateCurveProbe();
        }

        private bool _isRevertingStartupToggle;

        private bool SetStartup(bool enable)
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", true);

                // Disabling when the Run key is absent already reflects the requested state.
                if (key == null) return !enable;

                const string appName = "FlowWheel";
                // Use Process.MainModule for reliable path (works with single-file publish)
                string? exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;

                if (string.IsNullOrEmpty(exePath))
                {
                    // Fallback to Assembly.Location
                    exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                }

                if (enable)
                {
                    if (string.IsNullOrEmpty(exePath)) return false;
                    string expected = $"\"{exePath}\"";
                    key.SetValue(appName, expected);
                    return string.Equals(key.GetValue(appName) as string, expected, StringComparison.Ordinal);
                }

                key.DeleteValue(appName, false);
                return key.GetValue(appName) == null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to set startup: {ex.Message}");
                return false;
            }
        }

        public void CloseForReal()
        {
            _allowClose = true;
            Close();
        }

        internal void SyncThemeFromSystem(bool dark)
        {
            if (_isDarkMode == dark) return;
            _isApplyingSystemTheme = true;
            try
            {
                ApplyThemeAndSync(dark);
                DarkModeToggle.IsOn = dark;
            }
            finally
            {
                _isApplyingSystemTheme = false;
            }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            StopAllListening();
            SaveWindowPlacement();
            ConfigManager.Save();
            if (!_allowClose)
            {
                e.Cancel = true;
                Hide();
            }
        }

        private void StopAllListening()
        {
            if (_isListening) StopListening();
            if (_isToggleHotkeyListening) StopToggleHotkeyListening();
            if (_isReadingModeListening) StopReadingModeListening();
            AutoScrollManager.IsRecordingHotkey = false;
        }

        private void UpdateRecordingFlag()
        {
            AutoScrollManager.IsRecordingHotkey = _isListening || _isToggleHotkeyListening || _isReadingModeListening;
        }

        private void StopOtherListeningSessions(string keep)
        {
            if (keep != "trigger" && _isListening) StopListening();
            if (keep != "toggle" && _isToggleHotkeyListening) StopToggleHotkeyListening();
            if (keep != "reading" && _isReadingModeListening) StopReadingModeListening();
            UpdateRecordingFlag();
        }

        protected override void OnClosed(EventArgs e)
        {
            StopAllListening();
            Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            LanguageManager.LanguageChanged -= OnLanguageChanged;
            ConfigManager.Current.PropertyChanged -= OnExternalPreferenceChanged;
            base.OnClosed(e);
        }
    }
}