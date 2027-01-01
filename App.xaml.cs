using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms; // Requires UseWindowsForms=true in csproj
using FlowWheel.Core;
using FlowWheel.UI;
using Application = System.Windows.Application;

namespace FlowWheel
{
    public partial class App : Application
    {
        private NotifyIcon? _notifyIcon;
        private MouseHook? _mouseHook;
        private KeyboardHook? _keyboardHook;
        private ScrollEngine? _scrollEngine;
        private WindowManager? _windowManager;
        private AutoScrollManager? _autoScrollManager;
        private SettingsWindow? _settingsWindow;

        private static System.Threading.Mutex? _singleInstanceMutex;
        // Only the process that owns the single-instance mutex may run CleanupResources
        // (which saves config). A second instance launched just to show the settings window
        // never loads config; letting its OnExit save would overwrite the real config with
        // fresh defaults.
        private bool _isPrimaryInstance;
        private const string SingleInstanceMutexName = "FlowWheel_SingleInstance_Mutex_v1";
        private const string ShowSettingsEventName = "FlowWheel_ShowSettings_Event_v1";
        private System.Threading.EventWaitHandle? _showSettingsEvent;

        // Hook watchdog: Windows can silently drop a low-level hook (callback timeout,
        // sleep/resume, session switch) while keeping the handle valid. "No events for a
        // long while" is the only reliable signal that it happened.
        private System.Threading.Timer? _hookWatchdog;
        private long _lastHookReinstallTicks;
        private const long HookSilenceThresholdMs = 45_000;
        private const long HookReinstallCooldownMs = 45_000;

        private bool _elevationBalloonActive;
        private volatile bool _showSettingsPending;
        private Microsoft.Win32.PowerModeChangedEventHandler? _powerModeHandler;
        private Microsoft.Win32.SessionSwitchEventHandler? _sessionSwitchHandler;
        private EventHandler? _languageChangedHandler;

        protected override async void OnStartup(StartupEventArgs e)
        {
            InstallGlobalExceptionHandlers();

            bool createdNew = false;
            bool elevatedRestart = false;
            try
            {
                foreach (var arg in e.Args ?? Array.Empty<string>())
                {
                    if (string.Equals(arg, "--elevated-restart", StringComparison.OrdinalIgnoreCase))
                    {
                        elevatedRestart = true;
                        break;
                    }
                }
            }
            catch { }

            // When relaunched via "Restart as administrator", the old (non-elevated) process
            // is still shutting down and may hold the mutex for a few hundred milliseconds.
            // Retry briefly before falling into the "already running" branch, otherwise the
            // brand-new elevated instance would silently exit and the app would disappear.
            int attempts = elevatedRestart ? 30 : 1;
            for (int attempt = 0; attempt < attempts && !createdNew; attempt++)
            {
                try
                {
                    _singleInstanceMutex = new System.Threading.Mutex(true, SingleInstanceMutexName, out createdNew);
                }
                catch (UnauthorizedAccessException)
                {
                    // Another instance owns the mutex at a higher integrity level (e.g. admin).
                    // Treat as already running instead of crashing on cross-integrity mutex open.
                    createdNew = false;
                }
                if (!createdNew)
                {
                    _singleInstanceMutex?.Dispose();
                    _singleInstanceMutex = null;
                    if (attempt < attempts - 1) System.Threading.Thread.Sleep(100);
                }
            }

            if (!createdNew)
            {
                _singleInstanceMutex?.Dispose();
                _singleInstanceMutex = null;

                // Instead of just showing a dead-end message box, ask the running
                // instance to open its settings window (critical when the tray icon
                // is hidden — otherwise settings become unreachable).
                try
                {
                    if (System.Threading.EventWaitHandle.TryOpenExisting(ShowSettingsEventName,
                            out var existingEvent))
                    {
                        existingEvent.Set();
                        existingEvent.Dispose();
                    }
                    else
                    {
                        System.Windows.MessageBox.Show(
                            "FlowWheel is already running.",
                            "FlowWheel",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }
                }
                catch
                {
                    System.Windows.MessageBox.Show(
                        "FlowWheel is already running.",
                        "FlowWheel",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }

                Shutdown();
                return;
            }

            _isPrimaryInstance = true;
            base.OnStartup(e);

            // Listen for "show settings" requests from second instances
            try
            {
                var showEvent = new System.Threading.EventWaitHandle(false,
                    System.Threading.EventResetMode.AutoReset, ShowSettingsEventName,
                    out bool eventCreatedNew);
                if (eventCreatedNew)
                {
                    _showSettingsEvent = showEvent;
                    var listener = new System.Threading.Thread(() =>
                    {
                        try
                        {
                            while (showEvent.WaitOne(System.Threading.Timeout.Infinite))
                            {
                                Dispatcher.InvokeAsync(() => ShowSettings());
                            }
                        }
                        catch (ObjectDisposedException) { }
                        catch { }
                    })
                    {
                        IsBackground = true,
                        Name = "FlowWheelShowSettingsListener"
                    };
                    listener.Start();
                }
                else
                {
                    showEvent.Dispose();
                }
            }
            catch
            {
                // Non-fatal: second instances will fall back to the message box
            }

            // Load config & apply the saved theme before the splash appears, so the
            // splash already renders in the correct language and colour scheme.
            ConfigManager.Load();
            LanguageManager.SetLanguage(ConfigManager.Current.Language);
            if (ConfigManager.Current.FollowSystemTheme)
            {
                ConfigManager.Current.IsDarkMode = ThemeManager.IsSystemDarkMode();
            }
            bool initialDark = ConfigManager.Current.FollowSystemTheme
                ? ThemeManager.IsSystemDarkMode()
                : ConfigManager.Current.IsDarkMode;
            ConfigManager.Current.IsDarkMode = initialDark;
            ThemeManager.ApplyTheme(initialDark);

            var splash = new SplashWindow();
            splash.Show();

            // Build the engine on a worker thread while the splash is visible, and keep the
            // splash up for a short minimum time so it does not flash on fast machines.
            var initTask = Task.Run(() =>
            {
                _windowManager = new WindowManager();
                _scrollEngine = new ScrollEngine();
            });
            await Task.Delay(420);

            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            try
            {
                await initTask;

                splash.SetStatus(GetString("SplashApplyingSettings"));

                if (_scrollEngine != null)
                {
                    _scrollEngine.ApplyConfig(ConfigManager.Current);
                    _scrollEngine.IsSyncEnabled = ConfigManager.Current.IsSyncScrollEnabled;
                    
                    // Set TickRate based on performance mode
                    _scrollEngine.TickRate = PerformanceTuning.GetTickRate(ConfigManager.Current.PerformanceMode);
                    // Keep the persisted value in sync so a later ApplyConfig() cannot
                    // silently reset the rate back to whatever was saved last time.
                    ConfigManager.Current.TickRate = _scrollEngine.TickRate;
                }

                _mouseHook = new MouseHook();
                try 
                {
                    _keyboardHook = new KeyboardHook();
                }
                catch { }

                // A failed SetWindowsHookEx used to be invisible (debug output only) and
                // left FlowWheel "running" but completely dead. Retry once, then tell the
                // user instead of failing silently.
                if (_mouseHook != null && !_mouseHook.IsHookInstalled)
                {
                    _mouseHook.Reinstall();
                }
                if (_mouseHook != null && !_mouseHook.IsHookInstalled)
                {
                    System.Windows.MessageBox.Show(
                        GetString("ErrHookInstallFailed"),
                        "FlowWheel",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
                
                splash.SetStatus(GetString("SplashInitializingEngine"));
                
                if (_mouseHook != null && _scrollEngine != null && _windowManager != null)
                {
                    _autoScrollManager = new AutoScrollManager(_mouseHook, _keyboardHook, _scrollEngine, _windowManager);
                    _autoScrollManager.IsEnabled = ConfigManager.Current.IsEnabled;
                    _autoScrollManager.ElevatedTargetDetected += (s, args) => ShowElevationBalloon();
                }

                splash.SetStatus(GetString("SplashStarting"));

                _notifyIcon = new NotifyIcon();
                LoadTrayIcon();
                _notifyIcon.Visible = !ConfigManager.Current.HideTrayIcon;
                _notifyIcon.Text = "FlowWheel";
                _notifyIcon.DoubleClick += (s, args) => ShowSettings();
                _notifyIcon.BalloonTipClicked += OnNotifyIconBalloonTipClicked;

                ConfigManager.Current.PropertyChanged += OnConfigPropertyChanged;

                UpdateTrayMenu();
                _languageChangedHandler = (s, args) => UpdateTrayMenu();
                LanguageManager.LanguageChanged += _languageChangedHandler;

                StartHookWatchdog();
                StartSystemThemeWatch();

                await splash.CloseSmoothlyAsync();
                // The splash uses layered-window drop shadows and short-lived visual trees.
                // Releasing them promptly keeps the steady-state tray footprint low; it only
                // runs once after startup and never blocks input handling.
                try
                {
                    GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
                    GC.WaitForPendingFinalizers();
                }
                catch { }
                if (_showSettingsPending) ShowSettings();
            }
            catch (Exception ex)
            {
                splash.Close();
                System.Windows.MessageBox.Show($"Startup Error: {ex.Message}", "FlowWheel Error");
                Shutdown();
            }
        }

        private Icon? _trayIconNormal;
        private Icon? _trayIconPaused;

        private void EnsureTrayIcons()
        {
            if (_trayIconNormal != null) return;
            try
            {
                string iconPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (System.IO.File.Exists(iconPath))
                {
                    // Pick the ICO frame that matches the actual tray icon size (16px at
                    // 100%, 20px at 125%, 24px at 150%, 32px at 200%) instead of letting
                    // Windows scale a single frame.
                    _trayIconNormal = new Icon(iconPath, SystemInformation.SmallIconSize);
                    // Paused state uses a grayscale version of the brand icon instead of
                    // a jarring yellow OS warning triangle.
                    using var bmp = new System.Drawing.Bitmap(_trayIconNormal.ToBitmap());
                    using (var g = System.Drawing.Graphics.FromImage(bmp))
                    using (var attrs = new System.Drawing.Imaging.ImageAttributes())
                    {
                        var cm = new System.Drawing.Imaging.ColorMatrix(new float[][]
                        {
                            new float[] { 0.299f, 0.299f, 0.299f, 0, 0 },
                            new float[] { 0.587f, 0.587f, 0.587f, 0, 0 },
                            new float[] { 0.114f, 0.114f, 0.114f, 0, 0 },
                            new float[] { 0, 0, 0, 0.75f, 0 },
                            new float[] { 0, 0, 0, 0, 1 }
                        });
                        attrs.SetColorMatrix(cm);
                        g.DrawImage(bmp, new System.Drawing.Rectangle(0, 0, bmp.Width, bmp.Height),
                            0, 0, bmp.Width, bmp.Height, System.Drawing.GraphicsUnit.Pixel, attrs);
                    }
                    IntPtr handle = bmp.GetHicon();
                    _trayIconPaused = (Icon)Icon.FromHandle(handle).Clone();
                    NativeMethods.DestroyIcon(handle);
                    bmp.Dispose();
                }
            }
            catch { }

            if (_trayIconNormal == null)
            {
                try
                {
                    string? exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                    _trayIconNormal = !string.IsNullOrEmpty(exePath) ? Icon.ExtractAssociatedIcon(exePath) : null;
                }
                catch { }
            }
        }

        private void LoadTrayIcon()
        {
            if (_notifyIcon == null) return;
            EnsureTrayIcons();
            _notifyIcon.Icon = _trayIconNormal ?? SystemIcons.Application;
        }

        #region Safety net, hook watchdog and UIPI

        /// <summary>
        /// Without this, any unhandled exception kills the process silently and leaves a
        /// ghost tray icon behind, so the user believes FlowWheel is still running.
        /// </summary>
        private void InstallGlobalExceptionHandlers()
        {
            DispatcherUnhandledException += (s, e) =>
            {
                LogCrash(e.Exception);
                // A tray app should outlive a transient UI exception (binding, animation,
                // window state). Swallow it and keep serving input.
                e.Handled = true;
            };

            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                LogCrash(e.ExceptionObject as Exception);
                // No way to recover here — at least make sure the tray icon disappears.
                try { _notifyIcon?.Dispose(); } catch { }
            };

            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                LogCrash(e.Exception);
                e.SetObserved();
            };
        }

        private static void LogCrash(Exception? ex)
        {
            try
            {
                string dir = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FlowWheel");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(dir, "crash.log"),
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\r\n");
            }
            catch { }
        }

        private long _lastObservedCursorMoveTick;
        private NativeMethods.POINT _lastObservedCursorPos;
        private bool _hasObservedCursor;
        private int _reinstallInProgress;
        private Microsoft.Win32.UserPreferenceChangedEventHandler? _userPrefHandler;

        private void StartSystemThemeWatch()
        {
            _userPrefHandler = (s, e) =>
            {
                if (e.Category != Microsoft.Win32.UserPreferenceCategory.General
                    && e.Category != Microsoft.Win32.UserPreferenceCategory.Color) return;
                Dispatcher.InvokeAsync(() =>
                {
                    if (!ConfigManager.Current.FollowSystemTheme) return;
                    bool dark = ThemeManager.IsSystemDarkMode();
                    if (dark == ConfigManager.Current.IsDarkMode) return;
                    ConfigManager.Current.IsDarkMode = dark;
                    ThemeManager.ApplyTheme(dark);
                    _settingsWindow?.SyncThemeFromSystem(dark);
                });
            };
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += _userPrefHandler;
        }

        private void StartHookWatchdog()
        {
            // Start "expired" so the very first genuine request (e.g. an immediate
            // sleep/resume) is not swallowed by the cooldown.
            _lastHookReinstallTicks = Environment.TickCount64 - HookReinstallCooldownMs;

            _powerModeHandler = (s, e) =>
            {
                if (e.Mode == Microsoft.Win32.PowerModes.Resume) RequestHookReinstall();
            };
            _sessionSwitchHandler = (s, e) =>
            {
                if (e.Reason == Microsoft.Win32.SessionSwitchReason.SessionUnlock
                    || e.Reason == Microsoft.Win32.SessionSwitchReason.SessionLogon)
                    RequestHookReinstall();
            };
            Microsoft.Win32.SystemEvents.PowerModeChanged += _powerModeHandler;
            Microsoft.Win32.SystemEvents.SessionSwitch += _sessionSwitchHandler;

            _hookWatchdog = new System.Threading.Timer(_ =>
            {
                try
                {
                    bool mouseInstalled = _mouseHook == null || _mouseHook.IsHookInstalled;
                    bool keyboardInstalled = _keyboardHook == null || _keyboardHook.IsHookInstalled;

                    // Idle reading for 45s is NORMAL. Only suspect a silently-dropped mouse
                    // hook if the physical cursor actually moved recently yet the hook has
                    // not seen any mouse callback for over 35 seconds.
                    long now = Environment.TickCount64;
                    if (NativeMethods.GetCursorPos(out var pt))
                    {
                        if (!_hasObservedCursor || pt.x != _lastObservedCursorPos.x || pt.y != _lastObservedCursorPos.y)
                        {
                            _lastObservedCursorPos = pt;
                            _lastObservedCursorMoveTick = now;
                            _hasObservedCursor = true;
                        }
                    }

                    long hookSilenceMs = _mouseHook != null ? now - _mouseHook.LastEventTicks : 0;
                    bool cursorMovedRecently = now - _lastObservedCursorMoveTick < 15_000;
                    bool hookMissedMovement = cursorMovedRecently && _mouseHook != null && hookSilenceMs > 35_000;

                    if (!mouseInstalled || !keyboardInstalled || hookMissedMovement)
                        RequestHookReinstall();
                }
                catch { }
            }, null, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(15));
        }

        private void RequestHookReinstall()
        {
            long now = Environment.TickCount64;
            // Atomic compare-exchange prevents Timer + SystemEvents threads racing the cooldown.
            while (true)
            {
                long last = Interlocked.Read(ref _lastHookReinstallTicks);
                if (now - last < HookReinstallCooldownMs) return;
                if (Interlocked.CompareExchange(ref _lastHookReinstallTicks, now, last) == last) break;
            }

            if (Interlocked.CompareExchange(ref _reinstallInProgress, 1, 0) != 0) return;
            try
            {
                // WH_MOUSE_LL/WH_KEYBOARD_LL callbacks are dispatched on the thread that called
                // SetWindowsHookEx. Reinstalling from a timer/worker thread installs onto a
                // thread with no message loop and kills the hook forever. Marshal to UI thread.
                if (!Dispatcher.CheckAccess()) Dispatcher.Invoke(ReinstallHooksCore);
                else ReinstallHooksCore();
            }
            catch { }
            finally
            {
                Volatile.Write(ref _reinstallInProgress, 0);
            }
        }

        private void ReinstallHooksCore()
        {
            try
            {
                _mouseHook?.Reinstall();
                _keyboardHook?.Reinstall();
            }
            catch { }
        }

        /// <summary>
        /// UIPI: when the target window belongs to an elevated process, FlowWheel simply
        /// cannot control it. Say so and offer a one-click elevated restart.
        /// </summary>
        private void ShowElevationBalloon()
        {
            // ElevatedTargetDetected fires on the low-level hook thread. WinForms
            // NotifyIcon and tray state must be touched on the WPF UI thread.
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(ShowElevationBalloon));
                return;
            }
            if (_notifyIcon == null || !_notifyIcon.Visible) return;

            _elevationBalloonActive = true;
            _notifyIcon.BalloonTipTitle = GetString("TrayElevationTitle");
            _notifyIcon.BalloonTipText = GetString("TrayElevationText");
            _notifyIcon.BalloonTipIcon = ToolTipIcon.Warning;
            _notifyIcon.ShowBalloonTip(10000);
        }

        private void OnNotifyIconBalloonTipClicked(object? sender, EventArgs e)
        {
            if (!_elevationBalloonActive) return;
            _elevationBalloonActive = false;

            if (PrivilegeHelper.TryRestartAsAdmin())
            {
                ExitApp();
            }
        }

        #endregion

        private void UpdateTrayMenu()
        {
            if (_notifyIcon == null) return;

            bool isEnabled = ConfigManager.Current.IsEnabled;

            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add(GetString("TraySettings"), null, (s, args) => ShowSettings());
            contextMenu.Items.Add(new ToolStripMenuItem(GetString("TrayToggle"), null, (s, args) => ToggleEnable())
            {
                Checked = isEnabled
            });
            contextMenu.Items.Add(new ToolStripMenuItem(GetString("TraySmoothWheel"), null, (s, args) => ToggleSmoothWheel())
            {
                Checked = ConfigManager.Current.SmoothWheelEnabled
            });
            var feelMenu = new ToolStripMenuItem(GetString("TrayFeelPresets"));
            foreach (var preset in new[] { FeelPreset.Gentle, FeelPreset.Balanced, FeelPreset.Swift, FeelPreset.Precise })
            {
                var item = new ToolStripMenuItem(GetString("Feel" + preset)) { Tag = preset };
                item.Click += (s, args) =>
                {
                    if (s is ToolStripMenuItem menuItem && menuItem.Tag is FeelPreset chosen)
                        ApplyFeelPreset(chosen);
                };
                feelMenu.DropDownItems.Add(item);
            }
            contextMenu.Items.Add(feelMenu);
            contextMenu.Items.Add("-");
            contextMenu.Items.Add(GetString("TrayExit"), null, (s, args) => ExitApp());

            var oldMenu = _notifyIcon.ContextMenuStrip;
            _notifyIcon.ContextMenuStrip = contextMenu;
            // Release the previous menu's window handle; rebuilding it on every language
            // change used to leak handles.
            oldMenu?.Dispose();

            ApplyTrayEnabledVisual(isEnabled);
        }

        private void ApplyTrayEnabledVisual(bool isEnabled)
        {
            if (_notifyIcon == null) return;
            _notifyIcon.Text = isEnabled ? GetString("TrayRunning") : GetString("TrayPaused");
            EnsureTrayIcons();
            _notifyIcon.Icon = (isEnabled ? _trayIconNormal : (_trayIconPaused ?? _trayIconNormal)) ?? SystemIcons.Application;
        }

        private void OnConfigPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ConfigManager.Current.HideTrayIcon))
            {
                if (_notifyIcon != null)
                    _notifyIcon.Visible = !ConfigManager.Current.HideTrayIcon;
                return;
            }

            if (e.PropertyName == nameof(ConfigManager.Current.IsEnabled)
                || e.PropertyName == nameof(ConfigManager.Current.SmoothWheelEnabled))
            {
                // Keep tooltip, icon and menu check states in sync when auto-scroll or
                // smooth wheel is toggled from settings, tray menu or a global hotkey.
                Dispatcher.InvokeAsync(UpdateTrayMenu);
            }
        }

        private string GetString(string key)
        {
            try
            {
                return Application.Current.FindResource(key) as string ?? key;
            }
            catch
            {
                return key;
            }
        }

        private void ShowSettings()
        {
            if (_isDisposed) return;
            if (_scrollEngine == null || _autoScrollManager == null || _windowManager == null)
            {
                // A second launch during startup signals before the engine/tray exist.
                // Queue the request instead of dropping it on the floor.
                _showSettingsPending = true;
                return;
            }
            _showSettingsPending = false;

            // SettingsWindow cancels Close() and hides to tray, so IsLoaded becomes false on
            // every hide. Reusing the single instance avoids leaking a window tree and its
            // global SystemEvents/LanguageManager subscriptions on every reopen. Re-merge
            // WPF-UI resources if they were released while the window was hidden.
            UiResources.EnsureLoaded(ConfigManager.Current.IsDarkMode);
            if (_settingsWindow == null)
            {
                _settingsWindow = new SettingsWindow(_scrollEngine, _autoScrollManager, _windowManager, _mouseHook, _keyboardHook);
            }
            if (_settingsWindow.WindowState == WindowState.Minimized)
                _settingsWindow.WindowState = WindowState.Normal;
            _settingsWindow.Show();
            _settingsWindow.Activate();
        }

        private void ToggleEnable()
        {
            if (_autoScrollManager == null || _notifyIcon == null) return;
            _autoScrollManager.IsEnabled = !_autoScrollManager.IsEnabled;
            ConfigManager.Current.IsEnabled = _autoScrollManager.IsEnabled;
            ConfigManager.Save();
            UpdateTrayMenu();
        }

        private void ToggleSmoothWheel()
        {
            ConfigManager.Current.SmoothWheelEnabled = !ConfigManager.Current.SmoothWheelEnabled;
            ConfigManager.Save();
            UpdateTrayMenu();
        }

        private void ApplyFeelPreset(FeelPreset preset)
        {
            FeelPresetCatalog.Apply(ConfigManager.Current, preset);
            try { _scrollEngine?.ApplyConfig(ConfigManager.Current); } catch { }
            ConfigManager.Save();
            _settingsWindow?.RefreshMotionFromConfig();
            UpdateTrayMenu();
        }

        private bool _isDisposed = false;
        private bool _resourcesDisposed = false;

        /// <summary>
        /// Launches the detached apply script that replaces the exe once this process exits,
        /// then shuts FlowWheel down cleanly. Returns false (and keeps running) if the helper
        /// could not be started.
        /// </summary>
        public bool ApplyStagedUpdateAndRestart(StagedUpdate staged)
        {
            if (_isDisposed) return false;
            try
            {
                UpdateInstaller.LaunchApplyScript(staged, Environment.ProcessId);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    string.Format(GetString("UpdateErrLaunch"), ex.Message),
                    "FlowWheel", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            ExitApp();
            return true;
        }

        private void ExitApp()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            CleanupResources();
            Shutdown();
        }

        private void CleanupResources()
        {
            if (_resourcesDisposed) return;
            _resourcesDisposed = true;

            if (_userPrefHandler != null)
            {
                try { Microsoft.Win32.SystemEvents.UserPreferenceChanged -= _userPrefHandler; } catch { }
                _userPrefHandler = null;
            }
            if (_powerModeHandler != null)
            {
                try { Microsoft.Win32.SystemEvents.PowerModeChanged -= _powerModeHandler; } catch { }
                _powerModeHandler = null;
            }
            if (_sessionSwitchHandler != null)
            {
                try { Microsoft.Win32.SystemEvents.SessionSwitch -= _sessionSwitchHandler; } catch { }
                _sessionSwitchHandler = null;
            }
            if (_languageChangedHandler != null)
            {
                try { LanguageManager.LanguageChanged -= _languageChangedHandler; } catch { }
                _languageChangedHandler = null;
            }

            try { _hookWatchdog?.Dispose(); } catch { }
            _hookWatchdog = null;

            try { ConfigManager.Save(); } catch { }

            try { _settingsWindow?.CloseForReal(); } catch { }
            _settingsWindow = null;

            try { _autoScrollManager?.Dispose(); } catch { }
            _autoScrollManager = null;

            try { _mouseHook?.Dispose(); } catch { }
            _mouseHook = null;

            try { _keyboardHook?.Dispose(); } catch { }
            _keyboardHook = null;

            try { _scrollEngine?.Stop(); } catch { }

            if (_notifyIcon != null)
            {
                try { _notifyIcon.Visible = false; _notifyIcon.Dispose(); } catch { }
                _notifyIcon = null;
            }

            try { _trayIconNormal?.Dispose(); _trayIconPaused?.Dispose(); } catch { }
            _trayIconNormal = null;
            _trayIconPaused = null;

            try
            {
                _singleInstanceMutex?.ReleaseMutex();
                _singleInstanceMutex?.Dispose();
            }
            catch { }
            _singleInstanceMutex = null;

            try { _showSettingsEvent?.Dispose(); } catch { }
            _showSettingsEvent = null;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_isPrimaryInstance) CleanupResources();
            base.OnExit(e);
        }
    }
}
