using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FlowWheel.Core
{
    public class AppProfile : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public string ProcessName { get; set; } = "";
        public float Sensitivity { get; set; } = 0.8f;
        public int Deadzone { get; set; } = 20;

        private bool _useCustomSettings = false;
        public bool UseCustomSettings
        {
            get => _useCustomSettings;
            set
            {
                if (_useCustomSettings != value)
                {
                    _useCustomSettings = value;
                    OnPropertyChanged();
                }
            }
        }

        private bool _disableSmoothWheel = false;
        public bool DisableSmoothWheel
        {
            get => _disableSmoothWheel;
            set
            {
                if (_disableSmoothWheel != value)
                {
                    _disableSmoothWheel = value;
                    OnPropertyChanged();
                }
            }
        }

        public override string ToString() => ProcessName;
    }

    public enum PerformanceMode
    {
        PowerSaver,   // 省电模式 - 30Hz
        Balanced,     // 平衡模式 - 60Hz  
        HighPerformance // 高性能模式 - 120Hz
    }

    public enum AccelerationCurveType
    {
        Linear,      // 线性
        Exponential, // 指数
        Logarithmic, // 对数
        Sigmoid,     // S曲线
        Custom       // 自定义
    }

    public class CustomCurvePoint
    {
        public double X { get; set; } // 输入 (0-1)
        public double Y { get; set; } // 输出 (0-1)
        
        public CustomCurvePoint() { }
        
        public CustomCurvePoint(double x, double y)
        {
            X = Math.Clamp(x, 0, 1);
            Y = Math.Clamp(y, 0, 1);
        }
    }

    public class AppConfig : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        private string _language = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? "zh-CN" : "en-US";
        public string Language 
        { 
            get => _language; 
            set => SetField(ref _language, value); 
        }
        
        // 独立的灵敏度设置
        private float _sensitivity = 0.8f;
        public float Sensitivity 
        { 
            get => _sensitivity; 
            set => SetField(ref _sensitivity, value); 
        }
        
        private float _sensitivityVertical = 1.0f;
        public float SensitivityVertical 
        { 
            get => _sensitivityVertical; 
            set => SetField(ref _sensitivityVertical, value); 
        }
        
        private float _sensitivityHorizontal = 0.8f;
        public float SensitivityHorizontal 
        { 
            get => _sensitivityHorizontal; 
            set => SetField(ref _sensitivityHorizontal, value); 
        }
        
        private bool _useIndependentSensitivity = false;
        public bool UseIndependentSensitivity 
        { 
            get => _useIndependentSensitivity; 
            set => SetField(ref _useIndependentSensitivity, value); 
        }
        
        private int _deadzone = 20;
        public int Deadzone 
        { 
            get => _deadzone; 
            set => SetField(ref _deadzone, value); 
        }
        
        private int _deadzoneVertical = 20;
        public int DeadzoneVertical 
        { 
            get => _deadzoneVertical; 
            set => SetField(ref _deadzoneVertical, value); 
        }
        
        private int _deadzoneHorizontal = 20;
        public int DeadzoneHorizontal 
        { 
            get => _deadzoneHorizontal; 
            set => SetField(ref _deadzoneHorizontal, value); 
        }
        
        private bool _useIndependentDeadzone = false;
        public bool UseIndependentDeadzone 
        { 
            get => _useIndependentDeadzone; 
            set => SetField(ref _useIndependentDeadzone, value); 
        }
        
        private string _triggerKey = "MiddleMouse";
        public string TriggerKey 
        { 
            get => _triggerKey; 
            set => SetField(ref _triggerKey, value); 
        }
        
        private string _triggerMode = "Toggle";
        public string TriggerMode 
        { 
            get => _triggerMode; 
            set => SetField(ref _triggerMode, value); 
        }

        // 按住拖拽（Hold）模式下，松开触发键立即停止，不按甩动速度进入惯性滑行。
        private bool _stopOnRelease = false;
        public bool StopOnRelease
        {
            get => _stopOnRelease;
            set => SetField(ref _stopOnRelease, value);
        }
        
        private bool _isEnabled = true;
        public bool IsEnabled 
        { 
            get => _isEnabled; 
            set => SetField(ref _isEnabled, value); 
        }
        
        private bool _isSyncScrollEnabled = false;
        public bool IsSyncScrollEnabled 
        { 
            get => _isSyncScrollEnabled; 
            set => SetField(ref _isSyncScrollEnabled, value); 
        }
        
        private bool _isReadingModeEnabled = false;
        public bool IsReadingModeEnabled 
        { 
            get => _isReadingModeEnabled; 
            set => SetField(ref _isReadingModeEnabled, value); 
        }
        
        private bool _isWhitelistMode = false;
        public bool IsWhitelistMode 
        { 
            get => _isWhitelistMode; 
            set => SetField(ref _isWhitelistMode, value); 
        }
        
        private string _toggleHotkey = "Ctrl+Alt+S";
        public string ToggleHotkey 
        { 
            get => _toggleHotkey; 
            set => SetField(ref _toggleHotkey, value); 
        }
        
        private string _readingModeHotkey = "Ctrl+Alt+R";
        public string ReadingModeHotkey 
        { 
            get => _readingModeHotkey; 
            set => SetField(ref _readingModeHotkey, value); 
        }
        
        private int _middleClickDelay = 0;
        public int MiddleClickDelay 
        { 
            get => _middleClickDelay; 
            set => SetField(ref _middleClickDelay, value); 
        }
        
        private bool _delayStartEnabled = false;
        public bool DelayStartEnabled
        {
            get => _delayStartEnabled;
            set => SetField(ref _delayStartEnabled, value);
        }
        
        private bool _isDarkMode = false;
        public bool IsDarkMode 
        { 
            get => _isDarkMode; 
            set => SetField(ref _isDarkMode, value); 
        }
        
        private bool _startupEnabled = false;
        public bool StartupEnabled 
        { 
            get => _startupEnabled; 
            set => SetField(ref _startupEnabled, value); 
        }
        
        private bool _hideTrayIcon = false;
        public bool HideTrayIcon 
        { 
            get => _hideTrayIcon; 
            set => SetField(ref _hideTrayIcon, value); 
        }
        
        private PerformanceMode _performanceMode = PerformanceMode.Balanced;
        public PerformanceMode PerformanceMode 
        { 
            get => _performanceMode; 
            set => SetField(ref _performanceMode, value); 
        }
        
        // 阅读模式设置
        private float _readingModeSpeed = 30.0f;
        public float ReadingModeSpeed 
        { 
            get => _readingModeSpeed; 
            set => SetField(ref _readingModeSpeed, value); 
        }
        
        private float _readingModeMaxSpeed = 500.0f;
        public float ReadingModeMaxSpeed 
        { 
            get => _readingModeMaxSpeed; 
            set => SetField(ref _readingModeMaxSpeed, value); 
        }

        // 阅读模式中每格滚轮调整的速度（px/s）
        private float _readingModeSpeedStep = 20.0f;
        public float ReadingModeSpeedStep
        {
            get => _readingModeSpeedStep;
            set => SetField(ref _readingModeSpeedStep, value);
        }
        
        // 加速度曲线设置
        private AccelerationCurveType _accelerationCurve = AccelerationCurveType.Linear;
        public AccelerationCurveType AccelerationCurve 
        { 
            get => _accelerationCurve; 
            set => SetField(ref _accelerationCurve, value); 
        }
        
        private double _accelerationExponent = 1.5;
        public double AccelerationExponent 
        { 
            get => _accelerationExponent; 
            set => SetField(ref _accelerationExponent, value); 
        }
        
        private double _accelerationLogBase = 2.0;
        public double AccelerationLogBase 
        { 
            get => _accelerationLogBase; 
            set => SetField(ref _accelerationLogBase, value); 
        }
        
        private double _sigmoidMidpoint = 0.5;
        public double SigmoidMidpoint 
        { 
            get => _sigmoidMidpoint; 
            set => SetField(ref _sigmoidMidpoint, value); 
        }
        
        private double _sigmoidSteepness = 8.0;
        public double SigmoidSteepness 
        { 
            get => _sigmoidSteepness; 
            set => SetField(ref _sigmoidSteepness, value); 
        }
        
        private List<CustomCurvePoint> _customCurvePoints = new List<CustomCurvePoint>
        {
            new CustomCurvePoint(0.0, 0.0),
            new CustomCurvePoint(0.25, 0.15),
            new CustomCurvePoint(0.5, 0.4),
            new CustomCurvePoint(0.75, 0.7),
            new CustomCurvePoint(1.0, 1.0)
        };
        public List<CustomCurvePoint> CustomCurvePoints 
        { 
            get => _customCurvePoints; 
            set
            {
                // The editor mutates its working list in place on every drag move, while the
                // scroll loop may be enumerating this one. Keep an independent snapshot so a
                // curve edit cannot change the list under the engine mid-calculation.
                _customCurvePoints = value == null
                    ? new List<CustomCurvePoint>()
                    : new List<CustomCurvePoint>(value);
                OnPropertyChanged();
                global::FlowWheel.Core.AccelerationCurve.InvalidateCache();
            } 
        }
        
        // 高级参数
        private double _friction = 5.0;
        public double Friction 
        { 
            get => _friction; 
            set => SetField(ref _friction, value); 
        }
        
        private double _inertiaMultiplier = 1.0;
        public double InertiaMultiplier 
        { 
            get => _inertiaMultiplier; 
            set => SetField(ref _inertiaMultiplier, value); 
        }
        
        private double _responseTime = 0.04;
        public double ResponseTime 
        { 
            get => _responseTime; 
            set => SetField(ref _responseTime, value); 
        }
        
        private double _axisLockRatio = 1.8;
        public double AxisLockRatio 
        { 
            get => _axisLockRatio; 
            set => SetField(ref _axisLockRatio, value); 
        }
        
        private int _softStartRange = 12;
        public int SoftStartRange 
        { 
            get => _softStartRange; 
            set => SetField(ref _softStartRange, value); 
        }
        
        private double _maxScrollSpeed = 1500.0;
        public double MaxScrollSpeed 
        { 
            get => _maxScrollSpeed; 
            set => SetField(ref _maxScrollSpeed, value); 
        }
        
        private int _minStep = 15;
        public int MinStep
        {
            get => _minStep;
            set => SetField(ref _minStep, value);
        }
        
        private int _tickRate = 60;
        public int TickRate 
        { 
            get => _tickRate; 
            set => SetField(ref _tickRate, value); 
        }
        
        private bool _breakSpeedLimit = false;
        public bool BreakSpeedLimit 
        { 
            get => _breakSpeedLimit; 
            set => SetField(ref _breakSpeedLimit, value); 
        }
        
        private double _breakSpeedLimitMax = 5000.0;
        public double BreakSpeedLimitMax 
        { 
            get => _breakSpeedLimitMax; 
            set => SetField(ref _breakSpeedLimitMax, value); 
        }

        // 反向拖拽滚动：例如开启垂直反转后，鼠标向下拖动会让页面向上滚动。
        private bool _invertVerticalScroll = false;
        public bool InvertVerticalScroll
        {
            get => _invertVerticalScroll;
            set => SetField(ref _invertVerticalScroll, value);
        }

        private bool _invertHorizontalScroll = false;
        public bool InvertHorizontalScroll
        {
            get => _invertHorizontalScroll;
            set => SetField(ref _invertHorizontalScroll, value);
        }

        // 前台窗口处于全屏状态时暂停触发，避免游戏、全屏视频里中键误触。
        private bool _disableInFullscreen = false;
        public bool DisableInFullscreen
        {
            get => _disableInFullscreen;
            set => SetField(ref _disableInFullscreen, value);
        }
        
        private bool _showAdvancedSettings = false;
        public bool ShowAdvancedSettings 
        { 
            get => _showAdvancedSettings; 
            set => SetField(ref _showAdvancedSettings, value); 
        }
        
        // Smooth wheel: turns discrete wheel notches into an eased scrolling animation
        private bool _smoothWheelEnabled = false;
        public bool SmoothWheelEnabled
        {
            get => _smoothWheelEnabled;
            set => SetField(ref _smoothWheelEnabled, value);
        }

        private int _smoothWheelDuration = 150;
        public int SmoothWheelDuration
        {
            get => _smoothWheelDuration;
            set => SetField(ref _smoothWheelDuration, Math.Clamp(value, 60, 300));
        }

        // Follow the OS light/dark theme instead of the manual dark-mode switch
        private bool _followSystemTheme = false;
        public bool FollowSystemTheme
        {
            get => _followSystemTheme;
            set => SetField(ref _followSystemTheme, value);
        }

        // Custom Icon Settings
        private string _customIconPath = "";
        public string CustomIconPath
        {
            get => _customIconPath;
            set => SetField(ref _customIconPath, value ?? "");
        }

        // Settings window placement (double.NaN = first run, center on screen)
        private double _windowLeft = double.NaN;
        public double WindowLeft
        {
            get => _windowLeft;
            set => SetField(ref _windowLeft, value);
        }

        private double _windowTop = double.NaN;
        public double WindowTop
        {
            get => _windowTop;
            set => SetField(ref _windowTop, value);
        }

        private double _windowWidth = double.NaN;
        public double WindowWidth
        {
            get => _windowWidth;
            set => SetField(ref _windowWidth, value);
        }

        private double _windowHeight = double.NaN;
        public double WindowHeight
        {
            get => _windowHeight;
            set => SetField(ref _windowHeight, value);
        }

        // Last automatic update check (DateTime.UtcNow.Ticks); 0 = never checked
        private long _lastUpdateCheckTicks = 0;
        public long LastUpdateCheckTicks
        {
            get => _lastUpdateCheckTicks;
            set => SetField(ref _lastUpdateCheckTicks, value);
        }

        private string _latestAvailableUpdateTag = "";
        public string LatestAvailableUpdateTag
        {
            get => _latestAvailableUpdateTag;
            set => SetField(ref _latestAvailableUpdateTag, value ?? "");
        }

        // Last update tag the user explicitly skipped with "不更新". Auto-check stays quiet
        // for that exact version and announces again only when a newer tag is published.
        private string _skippedUpdateTag = "";
        public string SkippedUpdateTag
        {
            get => _skippedUpdateTag;
            set => SetField(ref _skippedUpdateTag, value ?? "");
        }

        private int _iconSize = 48; // Default size
        public int IconSize 
        {
            get => _iconSize;
            set => SetField(ref _iconSize, Math.Clamp(value, 24, 96)); // Limit: 24-96 pixels
        }
        
        public List<AppProfile> AppProfiles { get; set; } = new List<AppProfile>
        {
            new AppProfile { ProcessName = "flowwheel" },
            new AppProfile { ProcessName = "csgo" }, 
            new AppProfile { ProcessName = "valorant" },
            new AppProfile { ProcessName = "dota2" },
            new AppProfile { ProcessName = "league of legends" },
            new AppProfile { ProcessName = "overwatch" },
            new AppProfile { ProcessName = "r5apex" }
        };

        /// <summary>Clamp old or hand-edited settings before they reach timing-sensitive engine code.</summary>
        public void Normalize()
        {
            static double Finite(double value, double fallback, double min, double max) =>
                double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
            static float FiniteF(float value, float fallback, float min, float max) =>
                float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

            Language = Language == "zh-CN" ? "zh-CN" : "en-US";
            TriggerKey ??= "";
            TriggerMode = string.Equals(TriggerMode, "Hold", StringComparison.OrdinalIgnoreCase) ? "Hold" : "Toggle";
            ToggleHotkey ??= "";
            ReadingModeHotkey ??= "";
            LatestAvailableUpdateTag ??= "";
            SkippedUpdateTag ??= "";
            Sensitivity = FiniteF(Sensitivity, 0.8f, 0.1f, 3f);
            SensitivityVertical = FiniteF(SensitivityVertical, 1f, 0.1f, 5f);
            SensitivityHorizontal = FiniteF(SensitivityHorizontal, 0.8f, 0.1f, 5f);
            Deadzone = Math.Clamp(Deadzone, 5, 50);
            DeadzoneVertical = Math.Clamp(DeadzoneVertical, 5, 50);
            DeadzoneHorizontal = Math.Clamp(DeadzoneHorizontal, 5, 50);
            // Keep these ranges identical to the settings controls. A value that the UI
            // silently coerces would otherwise leave engine behaviour out of sync with it.
            MiddleClickDelay = MiddleClickDelay <= 0
                ? (DelayStartEnabled ? 50 : 0)
                : Math.Clamp(MiddleClickDelay, 50, 500);
            ReadingModeMaxSpeed = FiniteF(ReadingModeMaxSpeed, 500f, 100f, 1000f);
            ReadingModeSpeedStep = FiniteF(ReadingModeSpeedStep, 20f, 5f, 100f);
            ReadingModeSpeed = FiniteF(ReadingModeSpeed, 30f, 10f, 200f);
            ReadingModeSpeed = Math.Min(ReadingModeSpeed, ReadingModeMaxSpeed);
            AccelerationExponent = Finite(AccelerationExponent, 1.5, 0.5, 4);
            AccelerationLogBase = Finite(AccelerationLogBase, 2.0, 1.5, 10);
            SigmoidMidpoint = Finite(SigmoidMidpoint, 0.5, 0.1, 0.9);
            SigmoidSteepness = Finite(SigmoidSteepness, 8, 2, 20);
            Friction = Finite(Friction, 5.0, 1, 20);
            InertiaMultiplier = Finite(InertiaMultiplier, 1.0, 0.5, 3);
            ResponseTime = Finite(ResponseTime, 0.04, 0.01, 0.2);
            AxisLockRatio = Finite(AxisLockRatio, 1.8, 1, 5);
            SoftStartRange = Math.Clamp(SoftStartRange, 0, 50);
            BreakSpeedLimitMax = Finite(BreakSpeedLimitMax, 5000, 2000, 15000);
            double maxSpeedLimit = BreakSpeedLimit ? BreakSpeedLimitMax : 2000;
            MaxScrollSpeed = Finite(MaxScrollSpeed, 1500, 500, maxSpeedLimit);
            MinStep = Math.Clamp(MinStep, 1, 120);
            TickRate = Math.Clamp(TickRate, 15, 480);
            SmoothWheelDuration = Math.Clamp(SmoothWheelDuration, 60, 300);
            CustomIconPath ??= "";

            var points = new List<CustomCurvePoint>();
            foreach (var point in CustomCurvePoints ?? new List<CustomCurvePoint>())
            {
                if (point == null) continue;
                points.Add(new CustomCurvePoint(
                    Finite(point.X, 0, 0, 1), Finite(point.Y, 0, 0, 1)));
            }
            points.Sort((left, right) => left.X.CompareTo(right.X));
            var distinctPoints = new List<CustomCurvePoint>();
            foreach (var point in points)
            {
                // Equal X makes the interpolation denominator zero. Keep one point per
                // distinct X so an edited/corrupt curve can never feed NaN into the engine.
                if (distinctPoints.Count == 0 || point.X - distinctPoints[^1].X > 1e-9)
                    distinctPoints.Add(point);
            }
            CustomCurvePoints = distinctPoints.Count >= 2 ? distinctPoints : new AppConfig().CustomCurvePoints;

            var profiles = new List<AppProfile>();
            foreach (var profile in AppProfiles ?? new List<AppProfile>())
            {
                if (profile == null || string.IsNullOrWhiteSpace(profile.ProcessName)) continue;
                profile.ProcessName = profile.ProcessName.Trim();
                profile.Sensitivity = FiniteF(profile.Sensitivity, 0.8f, 0.1f, 3f);
                profile.Deadzone = Math.Clamp(profile.Deadzone, 5, 50);
                if (!profiles.Exists(p => string.Equals(p.ProcessName, profile.ProcessName, StringComparison.OrdinalIgnoreCase)))
                    profiles.Add(profile);
            }
            AppProfiles = profiles;
        }
    }

    public static class ConfigManager
    {
        private static string? _configPath;
        internal static string? ConfigPathOverride { get; set; }
        private static string ConfigPath => _configPath ??= ResolveConfigPath();
        private static readonly JsonSerializerOptions SaveOptions = new()
        {
            WriteIndented = true,
            // First-run window coordinates are NaN until the settings window closes.
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals
        };
        public static AppConfig Current { get; private set; } = new AppConfig();
        public static readonly AppConfig Defaults = new AppConfig();

        private static System.Threading.Timer? _debounceTimer;
        private static readonly object _debounceLock = new object();
        private const int DebounceIntervalMs = 300;

        /// <summary>
        /// Resolves where config.json lives:
        /// 1. A config.json next to the exe (portable install) keeps working as before.
        /// 2. Otherwise fall back to %APPDATA%\FlowWheel\config.json — the exe directory
        ///    is often read-only (Program Files), which silently broke saving before.
        /// </summary>
        private static string ResolveConfigPath()
        {
            if (!string.IsNullOrWhiteSpace(ConfigPathOverride))
            {
                string? overrideDirectory = Path.GetDirectoryName(ConfigPathOverride);
                if (!string.IsNullOrEmpty(overrideDirectory)) Directory.CreateDirectory(overrideDirectory);
                return ConfigPathOverride;
            }

            string portablePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
            if (File.Exists(portablePath) && IsPathWritable(portablePath))
                return portablePath;
            // Never choose the store by current elevation: an administrator restart would
            // otherwise switch from roaming data to the install directory and lose settings.

            try
            {
                string roamingDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FlowWheel");
                Directory.CreateDirectory(roamingDir);
                return Path.Combine(roamingDir, "config.json");
            }
            catch
            {
                return portablePath;
            }
        }

        private static bool IsPathWritable(string path)
        {
            try
            {
                using var fs = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var config = JsonSerializer.Deserialize<AppConfig>(json, SaveOptions);
                    if (config != null)
                    {
                        config.Normalize();
                        Current = config;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load config: {ex.Message}");
                // Keep the unreadable original before a later autosave replaces it with
                // defaults. The .bak is a recovery copy, never loaded automatically.
                try
                {
                    string sourcePath = ConfigPath;
                    if (File.Exists(sourcePath))
                        File.Copy(sourcePath, sourcePath + ".bak", overwrite: true);
                }
                catch (Exception backupError)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to back up unreadable config: {backupError.Message}");
                }
            }
        }

        public static object SaveSyncRoot { get; } = new object();

        /// <summary>Full path of the active config file.</summary>
        public static string ConfigFilePath => ConfigPath;

        /// <summary>Folder holding config.json (used by the "open config folder" button).</summary>
        public static string ConfigDirectory
        {
            get
            {
                string? dir = Path.GetDirectoryName(ConfigPath);
                return string.IsNullOrEmpty(dir) ? AppDomain.CurrentDomain.BaseDirectory : dir;
            }
        }

        /// <summary>Writes the current settings to a user-chosen backup file.</summary>
        public static bool ExportTo(string destinationPath, out string error)
        {
            try
            {
                string json = JsonSerializer.Serialize(Current, SaveOptions);
                string? dir = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(destinationPath, json);
                error = "";
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Loads a backup into the existing Current instance (so PropertyChanged subscribers
        /// stay attached), normalizes every field and backs up the old file before saving.
        /// </summary>
        public static bool ImportFrom(string sourcePath, out string error)
        {
            try
            {
                string json = File.ReadAllText(sourcePath);
                var imported = JsonSerializer.Deserialize<AppConfig>(json, SaveOptions);
                if (imported == null)
                {
                    error = "Empty or invalid configuration file.";
                    return false;
                }
                imported.Normalize();

                BackupConfigFile();
                CopyIntoCurrent(imported);
                Save();
                error = "";
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Restores every setting to factory defaults (a config.json.bak is kept).</summary>
        public static bool ResetAllToDefaults(out string error)
        {
            try
            {
                var defaults = new AppConfig();
                defaults.Normalize();
                BackupConfigFile();
                CopyIntoCurrent(defaults);
                Save();
                error = "";
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void BackupConfigFile()
        {
            try
            {
                if (File.Exists(ConfigPath))
                    File.Copy(ConfigPath, ConfigPath + ".bak", overwrite: true);
            }
            catch { }
        }

        private static void CopyIntoCurrent(AppConfig source)
        {
            foreach (var prop in typeof(AppConfig).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                if (!prop.CanRead || !prop.CanWrite) continue;
                try { prop.SetValue(Current, prop.GetValue(source)); }
                catch { }
            }
        }

        public static void Save()
        {
            try
            {
                lock (SaveSyncRoot)
                {
                    string json = JsonSerializer.Serialize(Current, SaveOptions);

                    // The folder may have been removed by a cleanup tool while FlowWheel is
                    // still running. Recreate it before the atomic temp-file swap.
                    string configPath = ConfigPath;
                    string? directory = Path.GetDirectoryName(configPath);
                    if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                    // Atomic write: serialize to a temp file first, then swap it in, so a
                    // crash mid-write can never leave a truncated config.json behind.
                    string tmpPath = configPath + ".tmp";
                    File.WriteAllText(tmpPath, json);
                    File.Move(tmpPath, configPath, overwrite: true);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save config: {ex.Message}");
            }
        }

        /// <summary>
        /// Debounced save - delays the actual save by 300ms, resetting the timer on each call.
        /// Ideal for Slider ValueChanged events to avoid I/O storms during drag.
        /// </summary>
        public static void DebouncedSave()
        {
            lock (_debounceLock)
            {
                if (_debounceTimer == null)
                {
                    _debounceTimer = new System.Threading.Timer(_ =>
                    {
                        try
                        {
                            System.Windows.Application.Current?.Dispatcher.InvokeAsync(() => Save());
                        }
                        catch { }
                    }, null, DebounceIntervalMs, System.Threading.Timeout.Infinite);
                }
                else
                {
                    _debounceTimer.Change(DebounceIntervalMs, System.Threading.Timeout.Infinite);
                }
            }
        }
    }
}
