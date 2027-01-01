using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using FlowWheel.Core;
using FlowWheel.UI;
using Application = System.Windows.Application;

namespace FlowWheel.Core
{
    public class AutoScrollManager : IDisposable
    {
        private readonly MouseHook _hook;
        private readonly KeyboardHook? _keyboardHook;
        private readonly ScrollEngine _engine;
        private readonly WindowManager _windowManager;
        private OverlayWindow? _overlay;
        // Coalesces visual updates into at most one pending Render-priority callback,
        // so a 1000Hz gaming mouse never queues a backlog of overlay redraws.
        private int _visualDispatchPending;
        private readonly object _visualSync = new object();
        private DirectionVector _pendingVisualDirection;
        private double _pendingVisualDistance;
        private DirectionVector _lastDirection;

        private volatile bool _isActive = false;
        private volatile bool _isEnabled = true;

        /// <summary>True while SettingsWindow is capturing a hotkey — triggers must stay dormant.</summary>
        private static bool _isRecordingHotkey;
        public static bool IsRecordingHotkey
        {
            get => Volatile.Read(ref _isRecordingHotkey);
            set => Volatile.Write(ref _isRecordingHotkey, value);
        }

        private string _triggerBaseKey = "MiddleMouse";
        private bool _triggerNeedsCtrl = false;
        private bool _triggerNeedsShift = false;
        private bool _triggerNeedsAlt = false;
        private bool _triggerNeedsWin = false;
        private int _triggerVkCode = 0;

        private string _lastParsedTriggerKey = "";

        // Singleton timer - reuse with Change() instead of Dispose+new per trigger
        private readonly System.Threading.Timer _middleClickDelayTimer;
        private bool _middleClickPending = false;
        private NativeMethods.POINT _pendingClickPoint;
        private long _pendingClickTime = 0;
        private readonly object _delayLock = new object();

        private readonly HotkeyMatcher _toggleHotkeyMatcher = new HotkeyMatcher();
        private readonly HotkeyMatcher _readingHotkeyMatcher = new HotkeyMatcher();

        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                if (_isEnabled == value) return;
                _isEnabled = value;
                // Disabling the feature from Settings or the tray must also release an active
                // drag. Otherwise input handlers turn off and the engine keeps scrolling.
                if (!value) StopAutoScroll();
            }
        }

        private void ParseTriggerKey(string triggerKey)
        {
            if (triggerKey == _lastParsedTriggerKey) return;
            _lastParsedTriggerKey = triggerKey;

            _triggerNeedsCtrl = false;
            _triggerNeedsShift = false;
            _triggerNeedsAlt = false;
            _triggerNeedsWin = false;
            _triggerVkCode = 0;

            string[] parts = triggerKey.Split('+');
            string? basePart = null;
            foreach (string rawPart in parts)
            {
                string part = rawPart.Trim();
                switch (part.ToLowerInvariant())
                {
                    case "ctrl":
                    case "control":
                        _triggerNeedsCtrl = true;
                        continue;
                    case "shift":
                        _triggerNeedsShift = true;
                        continue;
                    case "alt":
                        _triggerNeedsAlt = true;
                        continue;
                    case "win":
                    case "windows":
                        _triggerNeedsWin = true;
                        continue;
                    default:
                        if (part.Length > 0) basePart = part;
                        break;
                }
            }

            _triggerBaseKey = "";
            if (basePart != null)
            {
                string normalizedKey = basePart.ToLowerInvariant();
                if (KeyTokens.TryParseVirtualKey(basePart, out int virtualKey))
                {
                    _triggerVkCode = virtualKey;
                    _triggerBaseKey = KeyTokens.FromVirtualKey(virtualKey) ?? basePart;
                }
                else
                {
                    _triggerBaseKey = normalizedKey switch
                    {
                        "middlemouse" => "MiddleMouse",
                        "xbutton1" => "XButton1",
                        "xbutton2" => "XButton2",
                        _ => basePart
                    };
                }
            }
        }

        private bool CheckModifiers()
        {
            // Exact modifier match: a bare "MiddleMouse" trigger must not fire while
            // Ctrl/Shift/Alt/Win is held (those are usually app shortcuts like Ctrl+click).
            return _triggerNeedsCtrl == NativeMethods.IsCtrlPressed()
                && _triggerNeedsAlt == NativeMethods.IsAltPressed()
                && _triggerNeedsShift == NativeMethods.IsShiftPressed()
                && _triggerNeedsWin == NativeMethods.IsWinPressed();
        }

        public AutoScrollManager(MouseHook hook, KeyboardHook? keyboardHook, ScrollEngine engine, WindowManager windowManager)
        {
            _hook = hook;
            _keyboardHook = keyboardHook;
            _engine = engine;
            _windowManager = windowManager;

            // Initialize singleton delay timer (never fires until Change() is called)
            _middleClickDelayTimer = new System.Threading.Timer(OnMiddleClickDelayElapsed, null,
                System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);

            _hook.MouseEvent += OnMouseEvent;
            if (_keyboardHook != null)
            {
                _keyboardHook.KeyboardEvent += OnKeyboardEvent;
            }
            _engine.Stopped += OnEngineStopped;
            _engine.InertiaReleased += OnInertiaReleased;

            // The full-screen layered overlay is intentionally created on first use instead of
            // at startup: a hidden WPF transparent window still spins up a render device and
            // costs tens of MB for every tray-only session.
        }

        /// <summary>Creates the overlay lazily on the UI thread; cheap no-op once it exists.</summary>
        private OverlayWindow? EnsureOverlay()
        {
            if (_overlay != null) return _overlay;
            var app = Application.Current;
            if (app == null || !app.Dispatcher.CheckAccess()) return null;
            try
            {
                var overlay = new OverlayWindow();
                _ = new WindowInteropHelper(overlay).EnsureHandle();
                _overlay = overlay;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EnsureOverlay failed: {ex.Message}");
            }
            return _overlay;
        }

        private void OnKeyboardEvent(object? sender, KeyboardEventArgs e)
        {
            if (IsRecordingHotkey) return;

            bool isKeyDown = (e.Message == NativeMethods.WM_KEYDOWN || e.Message == NativeMethods.WM_SYSKEYDOWN);
            bool isKeyUp = (e.Message == NativeMethods.WM_KEYUP || e.Message == NativeMethods.WM_SYSKEYUP);

            // Auto-repeat: Windows re-sends WM_KEYDOWN ~30 times a second while a key is
            // held. Only the initial press may act, otherwise holding the trigger key
            // strobes auto-scroll on and off. Repeats of a press FlowWheel consumed must
            // stay consumed too; otherwise the foreground app receives a broken stream of
            // key-downs whose first key-down never arrived.
            if (isKeyUp)
            {
                bool consumedHotkey = e.VkCode == _consumedToggleKey || e.VkCode == _consumedReadingKey;
                if (e.VkCode == _consumedToggleKey) _consumedToggleKey = 0;
                if (e.VkCode == _consumedReadingKey) _consumedReadingKey = 0;
                if (consumedHotkey)
                {
                    e.Handled = true;
                    return;
                }
            }

            if (isKeyDown && e.IsRepeat)
            {
                if (e.VkCode == _consumedToggleKey || e.VkCode == _consumedReadingKey || e.VkCode == _consumedTriggerKey)
                    e.Handled = true;
                return;
            }

            if (isKeyDown)
            {
                // 单快捷键切换模式：按下切换启动/停止
                if (IsToggleHotkeyMatch(e.VkCode))
                {
                    _consumedToggleKey = e.VkCode;
                    if (_isEnabled)
                    {
                        StopAutoScroll();
                        _isEnabled = false;
                        ConfigManager.Current.IsEnabled = false;
                    }
                    else
                    {
                        _isEnabled = true;
                        ConfigManager.Current.IsEnabled = true;
                    }
                    // Never do synchronous file I/O inside a low-level hook callback —
                    // exceeding the hook timeout gets the hook silently removed by Windows.
                    ConfigManager.DebouncedSave();
                    e.Handled = true;
                    return;
                }
            }

            if (!_isEnabled) return;

            // Esc stops any active drag, inertia or reading mode without being swallowed:
            // the key still reaches the foreground app (e.g. to close a menu or dialog).
            if (isKeyDown && e.VkCode == 0x1B && _isActive)
            {
                StopAutoScroll();
                return;
            }

            if (isKeyDown && ConfigManager.Current.IsReadingModeEnabled && IsReadingModeHotkeyMatch(e.VkCode))
            {
                // Reserve and swallow the reading hotkey only while the feature is on;
                // a disabled optional feature must not steal the app's shortcut.
                _consumedReadingKey = e.VkCode;
                ToggleReadingModeFromHotkey();
                e.Handled = true;
                return;
            }

            ParseTriggerKey(ConfigManager.Current.TriggerKey);

            if (_triggerVkCode > 0 && e.VkCode == _triggerVkCode)
            {
                bool consumedTriggerUp = isKeyUp && _consumedTriggerKey == e.VkCode;
                if (isKeyUp && _consumedTriggerKey == e.VkCode) _consumedTriggerKey = 0;
                // Key-up belongs to the press that started this Hold session; its modifiers
                // may already have been released, so do not require CheckModifiers here.
                if (isKeyUp && _holdKeyActive)
                {
                    _holdKeyActive = false;
                    if (_isActive)
                    {
                        if (_engine.CurrentState == ScrollState.Dragging)
                        {
                            _engine.ReleaseDrag(ConfigManager.Current.StopOnRelease);
                            Application.Current.Dispatcher.InvokeAsync(() => _overlay?.HideAnchor());
                        }
                        else
                        {
                            StopAutoScroll();
                        }
                    }
                    e.Handled = true;
                    return;
                }
                // A Toggle/Hold key-up following a consumed press must not reach the target
                // as an orphaned release. (A completed Hold release returned above.)
                if (isKeyUp && consumedTriggerUp)
                {
                    e.Handled = true;
                    return;
                }
                if (isKeyDown && CheckModifiers())
                {
                    if (!_isActive && _engine != null && _engine.CurrentState != ScrollState.ReadingMode
                        && ConfigManager.Current.DisableInFullscreen && _windowManager != null && _windowManager.IsForegroundFullscreen())
                        return;
                    if (!_isActive && _windowManager != null && _engine != null && _engine.CurrentState != ScrollState.ReadingMode)
                    {
                        NativeMethods.POINT checkPoint;
                        NativeMethods.GetCursorPos(out checkPoint);
                        // In a blacklisted app an idle trigger press must pass through untouched,
                        // otherwise the game/app never receives the user's trigger key at all.
                        if (_windowManager.CheckProcessState(checkPoint).isBlocked) return;
                    }

                    _consumedTriggerKey = e.VkCode;
                    string mode = ConfigManager.Current.TriggerMode;

                    if (_engine != null && _engine.CurrentState == ScrollState.ReadingMode)
                    {
                        StopAutoScroll();
                        e.Handled = true;
                        return;
                    }

                    if (mode == "Hold")
                    {
                        if (_isActive) StopAutoScroll();

                        NativeMethods.POINT pt;
                        NativeMethods.GetCursorPos(out pt);
                        ExecuteTriggerDown(mode, pt);
                        _holdKeyActive = mode == "Hold" && _isActive;
                    }
                    else
                    {
                        ToggleAutoScroll();
                    }
                    e.Handled = true;
                }
            }
        }

        private void ToggleReadingModeFromHotkey()
        {
            NativeMethods.POINT pt;
            NativeMethods.GetCursorPos(out pt);
            if (_engine.CurrentState != ScrollState.ReadingMode && ConfigManager.Current.DisableInFullscreen
                && _windowManager.IsForegroundFullscreen()) return;
            var (isBlocked, _) = _windowManager.CheckProcessState(pt);
            if (isBlocked) return;
            if (_engine.CurrentState == ScrollState.ReadingMode)
                StopAutoScroll();
            else
                StartReadingMode(pt);
        }

        private bool IsReadingModeHotkeyMatch(int vkCode)
        {
            return _readingHotkeyMatcher.IsMatch(vkCode, ConfigManager.Current.ReadingModeHotkey);
        }

        private bool IsToggleHotkeyMatch(int vkCode)
        {
            return _toggleHotkeyMatcher.IsMatch(vkCode, ConfigManager.Current.ToggleHotkey);
        }

        private void ToggleAutoScroll()
        {
            if (_isActive)
            {
                StopAutoScroll();
            }
            else
            {
                NativeMethods.POINT pt;
                NativeMethods.GetCursorPos(out pt);
                StartAutoScroll(pt);
            }
        }

        private bool _isDragging = false;
        // Hold sessions belong to the key/button that began them. Releasing Ctrl or Alt first
        // must not strand the session because key-up no longer satisfies the modifier check.
        private bool _holdMouseActive = false;
        private bool _holdKeyActive = false;
        // Virtual keys whose original key-down and auto-repeats FlowWheel consumed.
        // Cleared on the matching key-up so ordinary typing is never affected.
        private int _consumedToggleKey;
        private int _consumedReadingKey;
        private int _consumedTriggerKey;
        private string _consumedToggleMouse = "";
        private string _consumedReadingMouse = "";
        private string _consumedTriggerMouse = "";

        /// <summary>
        /// Applies scroll parameters for the current target. Uses the per-app profile
        /// when it defines custom settings, otherwise falls back to the global config.
        /// </summary>
        private void ApplyEngineSettings(AppProfile? profile)
        {
            var config = ConfigManager.Current;
            if (profile != null && profile.UseCustomSettings)
            {
                _engine.Sensitivity = profile.Sensitivity;
                _engine.Deadzone = profile.Deadzone;
                _engine.DeadzoneVertical = profile.Deadzone;
                _engine.DeadzoneHorizontal = profile.Deadzone;
                // Per-app values are single-axis numbers, so independent-axis mode has to
                // be off for them to actually apply.
                _engine.UseIndependentSensitivity = false;
                _engine.UseIndependentDeadzone = false;
            }
            else
            {
                _engine.Sensitivity = config.Sensitivity;
                _engine.Deadzone = config.Deadzone;
                _engine.DeadzoneVertical = config.DeadzoneVertical;
                _engine.DeadzoneHorizontal = config.DeadzoneHorizontal;
                _engine.UseIndependentSensitivity = config.UseIndependentSensitivity;
                _engine.UseIndependentDeadzone = config.UseIndependentDeadzone;
            }
        }

        private static string GetMouseButtonToken(MouseEventArgs e) => e.Message switch
        {
            NativeMethods.WM_MBUTTONDOWN or NativeMethods.WM_MBUTTONUP => "MiddleMouse",
            NativeMethods.WM_XBUTTONDOWN or NativeMethods.WM_XBUTTONUP when e.MouseData == 1 => "XButton1",
            NativeMethods.WM_XBUTTONDOWN or NativeMethods.WM_XBUTTONUP when e.MouseData == 2 => "XButton2",
            _ => ""
        };

        private void OnMouseEvent(object? sender, MouseEventArgs e)
        {
            if (IsRecordingHotkey) return;

            string mouseButton = GetMouseButtonToken(e);
            bool mouseDown = e.Message == NativeMethods.WM_MBUTTONDOWN || e.Message == NativeMethods.WM_XBUTTONDOWN;
            bool mouseUp = e.Message == NativeMethods.WM_MBUTTONUP || e.Message == NativeMethods.WM_XBUTTONUP;

            // Release the up paired with a button-down that FlowWheel consumed as a global
            // hotkey, even if the feature was toggled off while the button was held.
            if (mouseUp && mouseButton.Length > 0)
            {
                bool consumedHotkey = mouseButton == _consumedToggleMouse || mouseButton == _consumedReadingMouse;
                if (mouseButton == _consumedToggleMouse) _consumedToggleMouse = "";
                if (mouseButton == _consumedReadingMouse) _consumedReadingMouse = "";
                if (consumedHotkey)
                {
                    e.Handled = true;
                    return;
                }
            }

            // Pair trigger-button release with the trigger DOWN FlowWheel actually consumed,
            // regardless of whether the user already released Ctrl/Alt or toggled IsEnabled.
            // This prevents stuck _consumedTriggerMouse and orphan UP delivery to apps.
            if (mouseUp && mouseButton.Length > 0 && mouseButton == _consumedTriggerMouse)
            {
                string modeOnRelease = ConfigManager.Current.TriggerMode;
                _consumedTriggerMouse = "";
                _holdMouseActive = false;
                if (_delayLock != null)
                {
                    lock (_delayLock) _delayActivated = false;
                }
                if (_isDragging)
                {
                    _isDragging = false;
                    if (_engine != null && modeOnRelease == "Hold")
                    {
                        // 按住拖拽松手：开启「松手即停」时跳过惯性，直接停止。
                        _engine.ReleaseDrag(ConfigManager.Current.StopOnRelease);
                        Application.Current?.Dispatcher.InvokeAsync(() => _overlay?.HideAnchor());
                    }
                }
                e.Handled = true;
                return;
            }

            // The global toggle hotkey works while auto-scroll is paused, just like its
            // keyboard counterpart. The settings page captures mouse buttons here too.
            if (mouseDown && _toggleHotkeyMatcher.IsMouseButtonMatch(e.Message, e.MouseData, ConfigManager.Current.ToggleHotkey))
            {
                _consumedToggleMouse = mouseButton;
                if (_isEnabled)
                {
                    StopAutoScroll();
                    _isEnabled = false;
                    ConfigManager.Current.IsEnabled = false;
                }
                else
                {
                    _isEnabled = true;
                    ConfigManager.Current.IsEnabled = true;
                }
                ConfigManager.DebouncedSave();
                e.Handled = true;
                return;
            }

            if (!_isEnabled) return;

            // Mouse events run on the hook thread before any keyboard event may have
            // arrived — parse the trigger key here so mouse-only triggers work at all times.
            ParseTriggerKey(ConfigManager.Current.TriggerKey);

            if (mouseDown && ConfigManager.Current.IsReadingModeEnabled
                && _readingHotkeyMatcher.IsMouseButtonMatch(e.Message, e.MouseData, ConfigManager.Current.ReadingModeHotkey))
            {
                _consumedReadingMouse = mouseButton;
                ToggleReadingModeFromHotkey();
                e.Handled = true;
                return;
            }

            if (e.Message == NativeMethods.WM_MOUSEWHEEL && _engine.CurrentState == ScrollState.ReadingMode)
            {
                float delta = e.MouseData;
                float step = ConfigManager.Current.ReadingModeSpeedStep;
                _engine.AdjustReadingSpeed((delta / 120.0f) * step);
                Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    _overlay?.UpdateReadingSpeed(_engine.GetCurrentReadingSpeed());
                });
                e.Handled = true;
                return;
            }

            // Smooth wheel: intercept plain vertical wheel events while idle and replay
            // them as an eased animation. Modifier combinations (Ctrl+wheel zoom etc.),
            // active sessions, and blocked apps always pass through untouched.
            if (e.Message == NativeMethods.WM_MOUSEWHEEL && ConfigManager.Current.SmoothWheelEnabled)
            {
                var wheelTarget = _windowManager.CheckProcessState(e.Point);
                bool intercept = !_isActive
                    && !NativeMethods.IsCtrlPressed()
                    && !NativeMethods.IsShiftPressed()
                    && !NativeMethods.IsAltPressed()
                    && !NativeMethods.IsWinPressed()
                    && !(ConfigManager.Current.DisableInFullscreen && _windowManager.IsForegroundFullscreen())
                    && !wheelTarget.isBlocked
                    && wheelTarget.profile?.DisableSmoothWheel != true;

                if (intercept)
                {
                    e.Handled = true;
                    _engine.EnqueueSmoothWheel(e.MouseData);
                    return;
                }
            }

            bool isTriggerDown = false;
            bool isTriggerUp = false;

            switch (_triggerBaseKey)
            {
                case "MiddleMouse":
                    isTriggerDown = (e.Message == NativeMethods.WM_MBUTTONDOWN);
                    isTriggerUp = (e.Message == NativeMethods.WM_MBUTTONUP);
                    break;
                case "XButton1":
                    isTriggerDown = (e.Message == NativeMethods.WM_XBUTTONDOWN && e.MouseData == 1);
                    isTriggerUp = (e.Message == NativeMethods.WM_XBUTTONUP && e.MouseData == 1);
                    break;
                case "XButton2":
                    isTriggerDown = (e.Message == NativeMethods.WM_XBUTTONDOWN && e.MouseData == 2);
                    isTriggerUp = (e.Message == NativeMethods.WM_XBUTTONUP && e.MouseData == 2);
                    break;
            }

            string mode = ConfigManager.Current.TriggerMode;
            bool releaseHeldMouse = isTriggerUp && mode == "Hold" && _holdMouseActive;
            if (isTriggerDown || isTriggerUp)
            {
                if (!CheckModifiers() && !releaseHeldMouse)
                {
                    isTriggerDown = false;
                    isTriggerUp = false;
                }
            }

            if (isTriggerDown)
            {
                // 移除双击中键触发阅读模式的逻辑
                // 阅读模式现在仅通过 ReadingModeHotkey (Ctrl+Alt+R) 触发

                if (_engine.CurrentState == ScrollState.ReadingMode)
                {
                    _consumedTriggerMouse = mouseButton;
                    StopAutoScroll();
                    e.Handled = true;
                    return;
                }

                if (_isActive)
                {
                    _consumedTriggerMouse = mouseButton;
                    ExecuteTriggerDown(mode, e.Point, fromMouse: true);
                    e.Handled = true;
                    return;
                }

                // Idle trigger inside a fullscreen game/video: pass through untouched when
                // the user enabled auto-disable for fullscreen apps.
                if (ConfigManager.Current.DisableInFullscreen && _windowManager != null && _windowManager.IsForegroundFullscreen())
                    return;

                // Blacklisted app and idle session: do not consume the click or start the
                // delay timer. Otherwise blacklist entries cannot middle-click at all.
                if (_windowManager != null && _engine != null && _windowManager.CheckProcessState(e.Point).isBlocked)
                {
                    return;
                }

                // If delay has been activated but _isActive hasn't been set yet, suppress DOWN
                lock (_delayLock)
                {
                    if (_delayActivated)
                    {
                        e.Handled = true;
                        return;
                    }
                }

                int delay = ConfigManager.Current.MiddleClickDelay;
                if (ConfigManager.Current.DelayStartEnabled && delay > 0 && _triggerBaseKey == "MiddleMouse"
                    && !_triggerNeedsCtrl && !_triggerNeedsShift && !_triggerNeedsAlt && !_triggerNeedsWin)
                {
                    lock (_delayLock)
                    {
                        _middleClickPending = true;
                        _pendingClickPoint = e.Point;
                        _pendingClickTime = DateTime.Now.Ticks;

                        _middleClickDelayTimer.Change(delay, System.Threading.Timeout.Infinite);
                    }

                    return;
                }

                ExecuteTriggerDown(mode, e.Point, fromMouse: true);
                _consumedTriggerMouse = mouseButton;
                e.Handled = true;
                return;
            }

            if (isTriggerUp)
            {
                bool consumedTriggerUp = mouseButton.Length > 0 && _consumedTriggerMouse == mouseButton;
                if (consumedTriggerUp) _consumedTriggerMouse = "";
                _holdMouseActive = false;
                if (_triggerBaseKey == "MiddleMouse" && !_triggerNeedsCtrl && !_triggerNeedsShift && !_triggerNeedsAlt && !_triggerNeedsWin)
                {
                    lock (_delayLock)
                    {
                        if (_middleClickPending)
                        {
                            _middleClickPending = false;
                            _middleClickDelayTimer.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
                            _delayActivated = false;
                            return;  // 延时未触发，DOWN 已传递，UP 也不吞噬
                        }
                        if (_delayActivated)
                        {
                            _delayActivated = false;
                            if (mode == "Hold")
                            {
                                if (_isDragging)
                                {
                                    _isDragging = false;
                                    _engine.ReleaseDrag(ConfigManager.Current.StopOnRelease);
                                    Application.Current.Dispatcher.InvokeAsync(() => _overlay?.HideAnchor());
                                }
                                else
                                {
                                    // UP received before drag started (race condition):
                                    // The drag will start on UI thread later, but UP already arrived.
                                    // Flag it so the drag is released immediately after starting.
                                    _pendingRelease = true;
                                }
                            }
                            e.Handled = true;  // 延时触发时 DOWN 已传递但已发送合成UP终止原行为，物理UP需吞噬以防止干扰
                            return;
                        }
                    }

                    // Only swallow an UP whose DOWN FlowWheel consumed (handled by the
                    // _consumedTriggerMouse check above). Swallowing an unconsumed Toggle
                    // middle-UP leaves the foreground app thinking the middle button is stuck.
                    if (mode == "Toggle" && consumedTriggerUp)
                    {
                        e.Handled = true;
                        return;
                    }
                }

                if (mode == "Hold" && _isDragging)
                {
                    _isDragging = false;
                    _engine.ReleaseDrag(ConfigManager.Current.StopOnRelease);

                    Application.Current.Dispatcher.InvokeAsync(() => _overlay?.HideAnchor());
                    e.Handled = true;
                    return;
                }

                // XButton Toggle or a blocked Hold press had its down consumed; do not
                // deliver the matching up as an orphan to the foreground app.
                if (consumedTriggerUp)
                {
                    e.Handled = true;
                    return;
                }
            }

            if (_isActive)
            {
                if (e.Message == NativeMethods.WM_LBUTTONDOWN ||
                    e.Message == NativeMethods.WM_RBUTTONDOWN ||
                    (e.Message == NativeMethods.WM_MBUTTONDOWN && _triggerBaseKey != "MiddleMouse") ||
                    (e.Message == NativeMethods.WM_XBUTTONDOWN && !isTriggerDown))
                {
                    StopAutoScroll();
                    // 不设置 e.Handled = true，让点击事件传递给目标窗口
                    // 这样目标窗口能正常获得焦点和响应
                    return;
                }

                if (e.Message == NativeMethods.WM_MOUSEMOVE)
                {
                    if (_engine.CurrentState == ScrollState.Dragging)
                    {
                        _engine.UpdateDragPosition(e.Point);
                        UpdateVisuals(e.Point);
                    }
                }
            }
        }

        private void ExecuteTriggerDown(string mode, NativeMethods.POINT point, bool fromMouse = false)
        {
            if (mode == "Hold")
            {
                if (_isActive)
                {
                    // During inertia or any active state, stop immediately and restart
                    _engine.Stop();
                    _isActive = false;
                    CancelPendingMiddleClick();
                }

                _holdMouseActive = false;
                _holdKeyActive = false;
                var (isBlocked, profile) = _windowManager.CheckProcessState(point);
                if (!isBlocked)
                {
                    ApplyEngineSettings(profile);
                    _isDragging = true;
                    _holdMouseActive = fromMouse;
                    StartAutoScroll(point);
                }
            }
            else
            {
                if (_isActive)
                {
                    if (_engine.CurrentState == ScrollState.Dragging)
                    {
                        _engine.ReleaseDrag();
                        Application.Current.Dispatcher.InvokeAsync(() => _overlay?.HideAnchor());
                    }
                    else
                    {
                        // During inertia, stop and immediately restart so user doesn't have to wait
                        _engine.Stop();
                        _isActive = false;
                        CancelPendingMiddleClick();

                        var (isBlocked2, profile2) = _windowManager.CheckProcessState(point);
                        if (!isBlocked2)
                        {
                            ApplyEngineSettings(profile2);
                            StartAutoScroll(point);
                        }
                        return;
                    }
                }
                else
                {
                    var (isBlocked, profile) = _windowManager.CheckProcessState(point);
                    if (!isBlocked)
                    {
                        ApplyEngineSettings(profile);
                        StartAutoScroll(point);
                    }
                }
            }
        }

        private void CancelPendingMiddleClick()
        {
            lock (_delayLock)
            {
                if (_middleClickPending)
                {
                    _middleClickPending = false;
                    _middleClickDelayTimer.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
                }
                _delayActivated = false;
            }
            _pendingRelease = false;
        }

        private bool _delayActivated = false;
        private volatile bool _pendingRelease = false;

        private void OnMiddleClickDelayElapsed(object? state)
        {
            // Marshaling synchronously onto the UI thread (which also owns the mouse hook
            // callback) makes timer expiry and physical button-up mutually ordered: either
            // physical UP wins (and the dispatched body sees !_middleClickPending and exits),
            // or trigger activation completes fully before physical UP can be processed.
            void FireOnUiThread()
            {
                NativeMethods.POINT clickPoint;
                lock (_delayLock)
                {
                    if (!_middleClickPending) return;
                    _middleClickPending = false;
                    _delayActivated = true;
                    clickPoint = _pendingClickPoint;
                }

                string mode = ConfigManager.Current.TriggerMode;
                SendSyntheticMiddleUp(clickPoint);
                ExecuteTriggerDown(mode, clickPoint, fromMouse: true);
            }

            try
            {
                var dispatcher = Application.Current?.Dispatcher;
                if (dispatcher != null && !dispatcher.CheckAccess())
                    dispatcher.Invoke(FireOnUiThread);
                else
                    FireOnUiThread();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Delayed trigger dispatch failed: {ex.Message}");
            }
        }

        private void SendSyntheticMiddleUp(NativeMethods.POINT pt)
        {
            // dx/dy must stay 0: without MOUSEEVENTF_ABSOLUTE they are relative motion
            // and would physically move the cursor by (pt.x, pt.y) pixels.
            var input = new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_MOUSE,
                mi = new NativeMethods.MOUSEINPUT
                {
                    dx = 0,
                    dy = 0,
                    mouseData = 0,
                    dwFlags = NativeMethods.MOUSEEVENTF_MIDDLEUP,
                    time = 0,
                    dwExtraInfo = MouseHook.INJECTED_SIGNATURE
                }
            };
            NativeMethods.SendInput(1, new[] { input }, System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private NativeMethods.POINT _currentOrigin;

        /// <summary>
        /// Raised when scrolling was requested on a window FlowWheel cannot control because
        /// it belongs to an elevated process (UIPI). Lets the tray offer an elevated restart
        /// instead of failing silently.
        /// </summary>
        public event EventHandler? ElevatedTargetDetected;

        private long _lastElevationWarnTicks;
        private const long ElevationWarnCooldownTicks = 30 * TimeSpan.TicksPerSecond;

        private void WarnIfTargetIsElevated(NativeMethods.POINT pt)
        {
            // Elevated FlowWheel can control everything — no check needed at all.
            if (PrivilegeHelper.IsRunningAsAdmin()) return;

            long now = DateTime.UtcNow.Ticks;
            if (now - _lastElevationWarnTicks < ElevationWarnCooldownTicks) return;

            uint pid = _windowManager.GetPidAt(pt);
            if (pid == 0) return;

            if (PrivilegeHelper.IsProcessElevated(pid))
            {
                _lastElevationWarnTicks = now;
                ElevatedTargetDetected?.Invoke(this, EventArgs.Empty);
            }
        }

        private void StartReadingMode(NativeMethods.POINT origin)
        {
            CancelPendingMiddleClick();
            _isActive = true;
            _currentOrigin = origin;
            WarnIfTargetIsElevated(origin);

            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                var overlay = EnsureOverlay();
                if (overlay == null) return;

                overlay.Left = SystemParameters.VirtualScreenLeft;
                overlay.Top = SystemParameters.VirtualScreenTop;
                overlay.Width = SystemParameters.VirtualScreenWidth;
                overlay.Height = SystemParameters.VirtualScreenHeight;

                GetOverlayLocalOrigin(overlay, origin, out double logicalX, out double logicalY);

                overlay.ShowAnchor(logicalX, logicalY);
                overlay.SetReadingMode(true);
            });

            _engine.StartReadingMode(ConfigManager.Current.ReadingModeSpeed);
        }

        private void StartAutoScroll(NativeMethods.POINT origin)
        {
            _isActive = true;
            _currentOrigin = origin;
            _lastDirection = default;
            WarnIfTargetIsElevated(origin);

            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                var overlay = EnsureOverlay();
                if (overlay == null) return;

                overlay.Left = SystemParameters.VirtualScreenLeft;
                overlay.Top = SystemParameters.VirtualScreenTop;
                overlay.Width = SystemParameters.VirtualScreenWidth;
                overlay.Height = SystemParameters.VirtualScreenHeight;

                GetOverlayLocalOrigin(overlay, origin, out double logicalX, out double logicalY);

                overlay.ShowAnchor(logicalX, logicalY);
            });

            _engine.Start(origin);

            // If UP was received before drag started (Hold mode delay race condition),
            // release the drag immediately after it starts
            if (_pendingRelease)
            {
                _pendingRelease = false;
                _isDragging = false;
                _holdMouseActive = false;
                _holdKeyActive = false;
                _engine.ReleaseDrag(ConfigManager.Current.StopOnRelease);
                Application.Current.Dispatcher.InvokeAsync(() => _overlay?.HideAnchor());
            }
        }

        private void UpdateVisuals(NativeMethods.POINT current)
        {
            if (_engine.CurrentState == ScrollState.ReadingMode) return;

            int dx = current.x - _currentOrigin.x;
            int dy = current.y - _currentOrigin.y;
            var raw = DirectionVector.FromPointer(dx, dy);
            bool pulled = raw.Magnitude > _engine.Deadzone;
            var direction = pulled ? raw : default;
            _lastDirection = direction;

            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null) return;

            lock (_visualSync)
            {
                _pendingVisualDirection = direction;
                _pendingVisualDistance = raw.Magnitude;
            }
            if (Interlocked.CompareExchange(ref _visualDispatchPending, 1, 0) != 0) return;

            dispatcher.InvokeAsync(() =>
            {
                DirectionVector latestDir;
                double latestDist;
                lock (_visualSync)
                {
                    latestDir = _pendingVisualDirection;
                    latestDist = _pendingVisualDistance;
                }
                Volatile.Write(ref _visualDispatchPending, 0);
                _overlay?.UpdateDirection(latestDir);
                _overlay?.UpdateDistance(latestDist);
            }, System.Windows.Threading.DispatcherPriority.Render);
        }

        private static void GetOverlayLocalOrigin(OverlayWindow overlay, NativeMethods.POINT physicalOrigin, out double localX, out double localY)
        {
            // TransformFromDevice converts physical screen pixels to WPF device-independent
            // coordinates even on mixed-DPI or negative-coordinate multi-monitor layouts.
            System.Windows.Media.Matrix toDip = System.Windows.PresentationSource.FromVisual(overlay)?.CompositionTarget?.TransformFromDevice ?? System.Windows.Media.Matrix.Identity;
            var dipPoint = toDip.Transform(new System.Windows.Point(physicalOrigin.x, physicalOrigin.y));
            localX = dipPoint.X - overlay.Left;
            localY = dipPoint.Y - overlay.Top;
        }

        private void StopAutoScroll()
        {
            CancelPendingMiddleClick();
            _isActive = false;
            _holdMouseActive = false;
            _holdKeyActive = false;
            _engine.Stop();

            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                _overlay?.SetReadingMode(false);
                _overlay?.HideAnchor();
            });
        }

        private void OnInertiaReleased(object? sender, EventArgs e)
        {
            var direction = _lastDirection;
            Application.Current.Dispatcher.InvokeAsync(() => _overlay?.PlayReleaseRipple(direction));
        }

        private void OnEngineStopped(object? sender, EventArgs e)
        {
            // Only handle if still active — if _isActive is already false,
            // the user has already re-started and we must not hide the new anchor.
            if (_isActive)
            {
                _isActive = false;
                CancelPendingMiddleClick();
                Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    _overlay?.SetReadingMode(false);
                    _overlay?.HideAnchor();
                });
            }
        }

        public void Dispose()
        {
            CancelPendingMiddleClick();
            _middleClickDelayTimer.Dispose();
            _engine.Stop();
            _hook.MouseEvent -= OnMouseEvent;
            _engine.Stopped -= OnEngineStopped;
            _engine.InertiaReleased -= OnInertiaReleased;
            if (_keyboardHook != null)
            {
                _keyboardHook.KeyboardEvent -= OnKeyboardEvent;
            }
            Application.Current.Dispatcher.InvokeAsync(() => _overlay?.Close());
        }
    }
}
