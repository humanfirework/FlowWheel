using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using FlowWheel.Core;
using FlowWheel.UI;
using FlowWheel.UI.Controls;

namespace FlowWheel.Checks;

internal static class Program
{
    private static int _passed;

    [STAThread]
    private static int Main()
    {
        string isolatedDirectory = Path.Combine(Path.GetTempPath(), "FlowWheel.Checks-" + Environment.ProcessId);
        ConfigManager.ConfigPathOverride = Path.Combine(isolatedDirectory, "config.json");
        int exitCode = 0;
        try
        {
            try
            {
                Run("valid settings survive normalization", ValidSettings);
                Run("corrupt settings and duplicate curve X sanitize", CorruptSettings);
                Run("save recreates a missing config directory", SaveRecreatesDirectory);
                Run("unreadable config is backed up before any overwrite", CorruptConfigBackedUp);
                Run("captured key names resolve at runtime", Keys);
                Run("runtime trigger parser accepts captured keys and mouse buttons", TriggerParser);
                Run("direction vector cardinal and diagonal math", Directions);
                Run("real scroll engine directions, deadzone, and axis lock", EngineDirections);
                Run("custom curve handles duplicate X without NaN", Curve);
                Run("curve cache stays coherent under concurrent invalidation", CurveCacheConcurrency);
                Run("hidden overlay stops rendering and clears pulse/ripple", OverlayLifecycle);
                Run("custom toggle exposes a working UI Automation Toggle pattern", ToggleAccessibility);
                Run("disabled reading hotkey passes through to the app", DisabledReadingHotkey);
                Run("auto-repeats and releases of consumed hotkeys stay consumed", RepeatOwnership);
                Run("mouse buttons match global hotkeys and consumed releases stay paired", MouseHotkeys);
                Run("smooth wheel damper conserves total without late-notch spike", SmoothWheelDamperConservation);
                Run("trigger modifier order is irrelevant and hotkey recording passes input through", HotkeyRecordingIsolation);
                Run("toggle mode never swallows unconsumed middle-button release", UnownedMiddleReleasePassthrough);
                Run("overlay spring pushes with pull direction, overshoots and settles", SpringPushPhysics);
                Run("real mouse toggle hotkey pauses and resumes the manager", RealMouseToggle);
                Run("update tag parsing handles prefix, suffix, and invalid input", UpdateVersions);
                Run("performance modes map to tick, overlay and smooth-wheel rates", PerformanceModes);
                Run("config export/import round-trip, backup, malformed input and reset", ConfigBackupRoundTrip);
                Run("vector brand mark renders at 76px and 34px with crisp opaque artwork", BrandMarkVector);
                Run("monotone cubic custom curve stays smooth, exact and monotone", CurvePchip);
                Run("feel presets tune the engine without touching unrelated settings", FeelPresetsWork);
                Run("direction inversion flips drag output while preserving axis lock", InvertedEngineDirections);
                Run("new reading/fullscreen settings normalize and survive import", NewConfigFields);
                Run("update notes render into a native FlowDocument safely", UpdateNotesFlowDocument);
                Run("overlay is created lazily and Esc stops active scrolling", LazyOverlayAndEscStop);
                Run("per-app profile smooth-wheel exclusion persists", PerAppSmoothWheelExclusion);
                Run("stop-on-release halts immediately while default still glides", StopOnReleaseBehavior);
                Run("hook callbacks reuse event args and clear Handled each time", HookEventArgsReuse);
                Run("update package digest, staging and skipped-version config", UpdatePackagePipeline);
                Run("update install helper builds safe apply script and probe", UpdateInstallHelper);
                Run("update dialog exposes in-app download progress states", UpdateWindowStates);
                Console.WriteLine($"CHECKS_OK: {_passed} groups passed.");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CHECKS_FAILED: " + ex);
                exitCode = 1;
            }
        }
        finally
        {
            // The real mouse-toggle path schedules a debounced save. Stop it before removing
            // the isolated file so the checks never touch the user's %APPDATA% settings.
            var timer = typeof(ConfigManager).GetField("_debounceTimer", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as IDisposable;
            timer?.Dispose();
            ConfigManager.ConfigPathOverride = null;
            try { if (Directory.Exists(isolatedDirectory)) Directory.Delete(isolatedDirectory, true); }
            catch { }
        }
        return exitCode;
    }

    private static void Run(string name, Action check)
    {
        check();
        _passed++;
        Console.WriteLine("PASS " + name);
    }

    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void ValidSettings()
    {
        var c = new AppConfig { Friction = 7.5, Sensitivity = 1.1f, ReadingModeSpeed = 160, ReadingModeMaxSpeed = 500, MaxScrollSpeed = 1800 };
        c.Normalize();
        Expect(c.Friction == 7.5 && c.Sensitivity == 1.1f && c.ReadingModeSpeed == 160 && c.MaxScrollSpeed == 1800, "valid custom values changed");
        var boosted = new AppConfig { BreakSpeedLimit = true, MaxScrollSpeed = 4200, BreakSpeedLimitMax = 5000 };
        boosted.Normalize();
        Expect(boosted.MaxScrollSpeed == 4200, "break-speed mode lost valid max speed");
        var limited = new AppConfig { BreakSpeedLimit = false, MaxScrollSpeed = 4200 };
        limited.Normalize();
        Expect(limited.MaxScrollSpeed == 2000, "non-break mode did not cap to slider max");
    }

    private static void CorruptSettings()
    {
        var c = new AppConfig
        {
            Friction = double.NaN, MaxScrollSpeed = -5, MinStep = 100000, TickRate = 99999,
            TriggerMode = "bad", Language = "xx", TriggerKey = null!, ToggleHotkey = null!, ReadingModeHotkey = null!,
            CustomCurvePoints = null!, AppProfiles = null!, ReadingModeSpeed = 2000, ReadingModeMaxSpeed = 100,
            AccelerationExponent = double.PositiveInfinity, SmoothWheelDuration = 99999, DelayStartEnabled = true, MiddleClickDelay = 0
        };
        c.Normalize();
        Expect(c.Friction == 5.0 && c.MaxScrollSpeed == 500 && c.MinStep == 120 && c.TickRate == 480, "numeric bounds failed");
        Expect(c.TriggerMode == "Toggle" && c.Language == "en-US" && c.TriggerKey == "" && c.ToggleHotkey == "" && c.ReadingModeHotkey == "", "text fallback failed");
        Expect(c.ReadingModeMaxSpeed == 100 && c.ReadingModeSpeed == 100, "reading speed cap failed");
        Expect(c.AccelerationExponent == 1.5 && c.SmoothWheelDuration == 300 && c.MiddleClickDelay == 50, "curve/duration/delay fallback failed");
        Expect(c.CustomCurvePoints.Count >= 2 && c.AppProfiles.Count == 0, "collection fallback failed");

        var duplicate = new AppConfig();
        duplicate.CustomCurvePoints.Insert(0, new CustomCurvePoint(0.5, 0.1));
        duplicate.CustomCurvePoints.Add(new CustomCurvePoint(0.5, 0.9));
        duplicate.AppProfiles.Add(new AppProfile { ProcessName = " csgo " });
        duplicate.AppProfiles.Add(new AppProfile { ProcessName = "CSGO" });
        duplicate.Normalize();
        Expect(duplicate.CustomCurvePoints.Select(p => p.X).Distinct().Count() == duplicate.CustomCurvePoints.Count, "duplicate X survived normalization");
        Expect(duplicate.CustomCurvePoints.Zip(duplicate.CustomCurvePoints.Skip(1)).All(p => p.Second.X > p.First.X), "curve points are not strictly ordered");
        Expect(duplicate.AppProfiles.Count == 7 && duplicate.AppProfiles.Count(p => p.ProcessName.Equals("csgo", StringComparison.OrdinalIgnoreCase)) == 1, "profile de-duplication failed");
    }

    private static void SaveRecreatesDirectory()
    {
        string path = ConfigManager.ConfigPathOverride ?? throw new Exception("checks are not using an isolated config path");
        Expect(path.StartsWith(Path.Combine(Path.GetTempPath(), "FlowWheel.Checks-"), StringComparison.OrdinalIgnoreCase), "refusing to delete non-test config path");
        string directory = Path.GetDirectoryName(path)!;
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
        Expect(!Directory.Exists(directory), "test config directory was not removed");
        ConfigManager.Save();
        Expect(File.Exists(path), "Save did not recreate its missing parent directory");
        Expect(!File.Exists(path + ".tmp"), "atomic temp config remained after Save");
    }

    private static void CorruptConfigBackedUp()
    {
        string path = ConfigManager.ConfigPathOverride ?? throw new Exception("checks are not using an isolated config path");
        Expect(path.StartsWith(Path.Combine(Path.GetTempPath(), "FlowWheel.Checks-"), StringComparison.OrdinalIgnoreCase), "refusing to touch non-test config path");
        string original = "{ this is not valid config json";
        File.WriteAllText(path, original);
        ConfigManager.Load();
        string backup = path + ".bak";
        Expect(File.Exists(backup), "unreadable config was not backed up");
        Expect(File.ReadAllText(backup) == original, "backup does not preserve the unreadable original bytes");
        ConfigManager.Save();
        Expect(File.ReadAllText(backup) == original, "a later save overwrote the recovery backup");
    }

    private static void Keys()
    {
        var pairs = new (string Name, int Vk)[]
        {
            ("Space", 0x20), ("Return", 0x0D), ("Tab", 0x09), ("Up", 0x26), ("NumPad0", 0x60), ("NumPadDivide", 0x6F),
            ("OemPlus", 0xBB), ("OemQuestion", 0xBF), ("D0", 0x30), ("D9", 0x39), ("A", 0x41), ("Z", 0x5A), ("F1", 0x70), ("F24", 0x87)
        };
        foreach (var (name, vk) in pairs)
        {
            Expect(KeyTokens.TryParseVirtualKey(name, out int parsed) && parsed == vk, "could not parse " + name);
            Expect(KeyTokens.FromVirtualKey(vk) == name, "wrong canonical name for " + name);
        }
        Expect(KeyTokens.TryParseVirtualKey("z", out int lowerZ) && lowerZ == 0x5A, "lowercase letter alias failed");
        Expect(KeyTokens.TryParseVirtualKey("0", out int zero) && zero == 0x30, "plain digit failed");
        Expect(KeyTokens.TryParseVirtualKey("Enter", out int enter) && enter == 0x0D, "Enter alias failed");
        Expect(HotkeyMatcher.AreKeysEqual("Ctrl+Alt+S", "alt+s+ctrl"), "modifier order should compare equal");
        Expect(HotkeyMatcher.AreKeysEqual("Ctrl+Alt+S", "control+alt+s"), "Control/Ctrl aliases should conflict");
        Expect(HotkeyMatcher.AreKeysEqual("Win+Space", "windows+space"), "Win/Windows aliases should conflict");
        Expect(HotkeyMatcher.AreKeysEqual("Return", "Enter"), "Return/Enter aliases should conflict");
        Expect(HotkeyMatcher.AreKeysEqual("D0", "0"), "D0/0 aliases should conflict");
        Expect(!HotkeyMatcher.AreKeysEqual("Ctrl+Alt+S", "Ctrl+Alt+D"), "different keys must not conflict");
        Expect(!KeyTokens.TryParseVirtualKey("MiddleMouse", out _), "mouse token must not become a virtual key");
    }

    private static void TriggerParser()
    {
        var manager = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AutoScrollManager));
        var parse = typeof(AutoScrollManager).GetMethod("ParseTriggerKey", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var fields = typeof(AutoScrollManager).GetFields(BindingFlags.NonPublic | BindingFlags.Instance);
        int ParseVk(string text) { parse.Invoke(manager, new object[] { text }); return (int)fields.First(f => f.Name == "_triggerVkCode").GetValue(manager)!; }
        Expect(ParseVk("Space") == 0x20 && ParseVk("D0") == 0x30 && ParseVk("NumPadDivide") == 0x6F && ParseVk("Ctrl+Alt+OemPlus") == 0xBB, "captured key rejected by trigger parser");
        ParseVk("Ctrl+Alt+Win+Space");
        Expect((bool)fields.First(f => f.Name == "_triggerNeedsWin").GetValue(manager)!, "Win modifier missing");
        Expect(ParseVk("MiddleMouse") == 0 && (string)fields.First(f => f.Name == "_triggerBaseKey").GetValue(manager)! == "MiddleMouse", "mouse trigger regressed");
        ParseVk("Win+MiddleMouse");
        Expect((bool)fields.First(f => f.Name == "_triggerNeedsWin").GetValue(manager)!, "Win+MiddleMouse lost its modifier requirement");
        Expect((string)fields.First(f => f.Name == "_triggerBaseKey").GetValue(manager)! == "MiddleMouse", "Win+MiddleMouse lost its mouse base");

        var matcher = Activator.CreateInstance(typeof(HotkeyMatcher), true)!;
        typeof(HotkeyMatcher).GetMethod("ParseIfChanged", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(matcher, new object[] { "Ctrl+Shift+Win+Space" });
        Expect((int)typeof(HotkeyMatcher).GetField("_vkCode", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(matcher)! == 0x20, "HotkeyMatcher rejected Space");
        Expect((bool)typeof(HotkeyMatcher).GetField("_needsWin", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(matcher)!, "HotkeyMatcher lost Win");
    }

    private static void Directions()
    {
        var right = DirectionVector.FromPointer(4, 0);
        Expect(Math.Abs(right.X - 1) < 1e-9 && Math.Abs(right.Y) < 1e-9 && Math.Abs(right.Magnitude - 4) < 1e-9, "right vector wrong");
        var down = DirectionVector.FromPointer(0, 3);
        Expect(down.Cardinal.Down && !down.Cardinal.Up && !down.Cardinal.Left && !down.Cardinal.Right, "down cardinal flags wrong");
        var diagonal = DirectionVector.FromPointer(3, -4);
        Expect(Math.Abs(diagonal.X - 0.6) < 1e-9 && Math.Abs(diagonal.Y + 0.8) < 1e-9 && Math.Abs(diagonal.Magnitude - 5) < 1e-9, "diagonal normalization wrong");
        Expect(diagonal.Cardinal.Up && diagonal.Cardinal.Right && !diagonal.Cardinal.Down && !diagonal.Cardinal.Left, "diagonal flags wrong");
        Expect(DirectionVector.FromPointer(0, 0) == default, "zero vector should be neutral");
    }

    private static void EngineDirections()
    {
        var engine = new ScrollEngine();
        engine.ApplyConfig(new AppConfig { SoftStartRange = 0 });
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(ScrollEngine).GetProperty("CurrentState")!.SetValue(engine, ScrollState.Dragging);
        var originField = typeof(ScrollEngine).GetField("_origin", flags)!;
        var currentField = typeof(ScrollEngine).GetField("_current", flags)!;
        var calc = typeof(ScrollEngine).GetMethod("CalculateSpeed", flags)!;
        var vField = typeof(ScrollEngine).GetField("_currentSpeed", flags)!;
        var hField = typeof(ScrollEngine).GetField("_currentHSpeed", flags)!;
        (double v, double h) At(int dx, int dy)
        {
            originField.SetValue(engine, new NativeMethods.POINT { x = 0, y = 0 });
            currentField.SetValue(engine, new NativeMethods.POINT { x = dx, y = dy });
            calc.Invoke(engine, null);
            return ((double)vField.GetValue(engine)!, (double)hField.GetValue(engine)!);
        }
        var down = At(0, 100); Expect(down.v < -1 && down.h == 0, "down should emit negative vertical wheel only");
        var up = At(0, -100); Expect(up.v > 1 && up.h == 0, "up should emit positive vertical wheel only");
        var right = At(100, 0); Expect(right.h > 1 && right.v == 0, "right should emit positive horizontal wheel only");
        var left = At(-100, 0); Expect(left.h < -1 && left.v == 0, "left should emit negative horizontal wheel only");
        var downRight = At(100, 100); Expect(downRight.v < -1 && downRight.h > 1, "down-right should emit both negative V and positive H");
        var upRight = At(100, -100); Expect(upRight.v > 1 && upRight.h > 1, "up-right should emit both positive V and positive H");
        var downLeft = At(-100, 100); Expect(downLeft.v < -1 && downLeft.h < -1, "down-left should emit both negative V and negative H");
        var upLeft = At(-100, -100); Expect(upLeft.v > 1 && upLeft.h < -1, "up-left should emit positive V and negative H");
        var dead = At(10, 10); Expect(dead.v == 0 && dead.h == 0, "inside deadzone should emit no speed");
        var mostlyHorizontal = At(100, 30); Expect(mostlyHorizontal.v == 0 && mostlyHorizontal.h > 1, "axis lock should drop the small vertical component");
        var mostlyVertical = At(30, 100); Expect(mostlyVertical.h == 0 && mostlyVertical.v < -1, "axis lock should drop the small horizontal component");
    }

    private static void Curve()
    {
        var config = new AppConfig();
        var duplicate = new List<CustomCurvePoint> { new(0, 0), new(0, 0.3), new(0.5, 0.5), new(0.5, 0.8), new(1, 1) };
        for (int i = 0; i <= 100; i++)
        {
            double value = AccelerationCurve.ApplyCurveWithPoints(i / 100.0, duplicate);
            Expect(double.IsFinite(value) && value >= 0 && value <= 1, "custom duplicate-X curve produced invalid value");
        }
        Expect(AccelerationCurve.ApplyCurve(0.5, AccelerationCurveType.Linear, config) == 0.5, "linear midpoint wrong");
        Expect(AccelerationCurve.ApplyCurve(2, AccelerationCurveType.Linear, config) == 1, "upper input clamp wrong");
        Expect(AccelerationCurve.ApplyCurve(-2, AccelerationCurveType.Linear, config) == 0, "lower input clamp wrong");
        var editorList = new List<CustomCurvePoint>(config.CustomCurvePoints);
        config.CustomCurvePoints = editorList;
        Expect(!ReferenceEquals(config.CustomCurvePoints, editorList), "config still aliases the editor's mutable list");
        editorList[1] = new CustomCurvePoint(0.25, 0.123);
        Expect(config.CustomCurvePoints[1].Y != 0.123, "in-place editor drag changed the engine's snapshot");
    }

    private static void UpdateVersions()
    {
        var parser = typeof(UpdateManager).GetMethod("TryParseVersionFromTag", BindingFlags.NonPublic | BindingFlags.Static)!;
        Version Parse(string tag, bool expected)
        {
            object?[] args = { tag, null };
            bool ok = (bool)parser.Invoke(null, args)!;
            Expect(ok == expected, $"unexpected parse result for '{tag}'");
            return ok ? (Version)args[1]! : new Version(0, 0);
        }
        var stable = Parse("v1.9.1", true);
        Expect(stable.Major == 1 && stable.Minor == 9 && stable.Build == 1, "stable version parsed incorrectly");
        var pre = Parse("V1.9.1-beta.2", true);
        Expect(pre.Major == 1 && pre.Minor == 9 && pre.Build == 1, "prerelease suffix was not stripped");
        Expect(Parse("not-a-version", false) == new Version(0, 0), "invalid tag accepted");
        Expect(Parse("", false) == new Version(0, 0), "empty tag accepted");
        var canceled = UpdateManager.CheckForUpdatesAsync(new System.Threading.CancellationToken(true)).GetAwaiter().GetResult();
        Expect(canceled.Failure == UpdateManager.UpdateFailure.Canceled, "already-canceled request was not classified as Canceled");
        Expect(canceled.Failure != UpdateManager.UpdateFailure.Timeout, "user cancellation misclassified as timeout");
    }

    private static void RealMouseToggle()
    {
        var cfg = ConfigManager.Current;
        bool oldEnabled = cfg.IsEnabled;
        string oldHotkey = cfg.ToggleHotkey, oldTrigger = cfg.TriggerKey, oldReading = cfg.ReadingModeHotkey;
        cfg.IsEnabled = true; cfg.ToggleHotkey = "XButton2"; cfg.TriggerKey = ""; cfg.ReadingModeHotkey = "";
        var windowManager = new WindowManager();
        var engine = new ScrollEngine();
        var mouse = new MouseHook();
        var keyboard = new KeyboardHook();
        using var manager = new AutoScrollManager(mouse, keyboard, engine, windowManager);
        try
        {
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var handler = typeof(AutoScrollManager).GetMethod("OnMouseEvent", flags)!;
            var consumed = typeof(AutoScrollManager).GetField("_consumedToggleMouse", flags)!;
            MouseEventArgs Send(int message, int data)
            {
                var args = new MouseEventArgs(message, new NativeMethods.POINT { x = 10, y = 10 }, data);
                handler.Invoke(manager, new object?[] { null, args });
                return args;
            }
            Expect(Send(0x020B, 2).Handled, "mouse toggle down was not consumed");
            Expect(!manager.IsEnabled && !cfg.IsEnabled, "mouse toggle did not pause the feature");
            Expect((string)consumed.GetValue(manager)! == "XButton2", "mouse toggle down ownership missing");
            Expect(Send(0x020C, 2).Handled && (string)consumed.GetValue(manager)! == "", "mouse toggle release not paired");
            Expect(Send(0x020B, 2).Handled, "second mouse toggle down was not consumed");
            Expect(manager.IsEnabled && cfg.IsEnabled, "second mouse toggle did not resume the feature");
            Expect(Send(0x020C, 2).Handled, "second mouse toggle release not consumed");
        }
        finally
        {
            mouse.Dispose(); keyboard.Dispose();
            cfg.IsEnabled = oldEnabled; cfg.ToggleHotkey = oldHotkey; cfg.TriggerKey = oldTrigger; cfg.ReadingModeHotkey = oldReading;
        }
    }

    private static void MouseHotkeys()
    {
        var matcher = new HotkeyMatcher();
        Expect(matcher.IsMouseButtonMatch(0x0207, 0, "MiddleMouse"), "middle button hotkey did not match");
        Expect(matcher.IsMouseButtonMatch(0x020B, 1, "Ctrl+XButton1") == false, "modifier required was ignored");
        matcher = new HotkeyMatcher();
        Expect(matcher.IsMouseButtonMatch(0x020B, 1, "XButton1"), "XButton1 hotkey did not match");
        Expect(!matcher.IsMouseButtonMatch(0x020B, 2, "XButton1"), "wrong side button matched XButton1");
        matcher = new HotkeyMatcher();
        Expect(matcher.IsMouseButtonMatch(0x020B, 2, "XButton2"), "XButton2 hotkey did not match");
        Expect(!matcher.IsMouseButtonMatch(0x0207, 0, "Ctrl+Alt+S"), "keyboard hotkey matched a mouse down");

        var manager = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AutoScrollManager));
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var handler = typeof(AutoScrollManager).GetMethod("OnMouseEvent", flags)!;
        MouseEventArgs Send(int message, int data)
        {
            var args = new MouseEventArgs(message, new NativeMethods.POINT(), data);
            handler.Invoke(manager, new object?[] { null, args });
            return args;
        }
        typeof(AutoScrollManager).GetField("_consumedToggleMouse", flags)!.SetValue(manager, "XButton2");
        Expect(Send(0x020C, 2).Handled, "consumed toggle mouse hotkey release leaked");
        Expect((string)typeof(AutoScrollManager).GetField("_consumedToggleMouse", flags)!.GetValue(manager)! == "", "mouse toggle ownership not cleared");
        typeof(AutoScrollManager).GetField("_consumedReadingMouse", flags)!.SetValue(manager, "XButton1");
        Expect(Send(0x020C, 1).Handled, "consumed reading mouse hotkey release leaked");

        var config = ConfigManager.Current;
        string oldTrigger = config.TriggerKey, oldMode = config.TriggerMode;
        try
        {
            config.TriggerKey = "XButton1"; config.TriggerMode = "Toggle";
            typeof(AutoScrollManager).GetField("_isEnabled", flags)!.SetValue(manager, true);
            typeof(AutoScrollManager).GetField("_consumedTriggerMouse", flags)!.SetValue(manager, "XButton1");
            Expect(Send(0x020C, 1).Handled, "consumed XButton toggle trigger release leaked");
            Expect((string)typeof(AutoScrollManager).GetField("_consumedTriggerMouse", flags)!.GetValue(manager)! == "", "mouse trigger ownership not cleared");
        }
        finally
        {
            config.TriggerKey = oldTrigger; config.TriggerMode = oldMode;
        }
    }

    private static void RepeatOwnership()
    {
        var manager = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AutoScrollManager));
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(AutoScrollManager).GetField("_consumedToggleKey", flags)!.SetValue(manager, 0x52);
        typeof(AutoScrollManager).GetField("_consumedReadingKey", flags)!.SetValue(manager, 0x53);
        var handler = typeof(AutoScrollManager).GetMethod("OnKeyboardEvent", flags)!;
        KeyboardEventArgs Send(int message, int vk, bool repeat)
        {
            var args = new KeyboardEventArgs(message, vk, repeat);
            handler.Invoke(manager, new object?[] { null, args });
            return args;
        }
        Expect(Send(0x0100, 0x52, true).Handled, "consumed toggle hotkey repeat leaked");
        Expect(!Send(0x0100, 0x54, true).Handled, "unrelated key repeat was swallowed");
        Expect(Send(0x0101, 0x52, false).Handled, "consumed toggle hotkey release leaked");
        Expect((int)typeof(AutoScrollManager).GetField("_consumedToggleKey", flags)!.GetValue(manager)! == 0, "toggle ownership not cleared on release");
        Expect(Send(0x0100, 0x53, true).Handled, "consumed reading hotkey repeat leaked");
        Expect(Send(0x0101, 0x53, false).Handled, "consumed reading hotkey release leaked");
        Expect((int)typeof(AutoScrollManager).GetField("_consumedReadingKey", flags)!.GetValue(manager)! == 0, "reading ownership not cleared on release");
        Expect(!Send(0x0101, 0x54, false).Handled, "ordinary key release was swallowed");
    }

    private static void ToggleAccessibility()
    {
        var toggle = new ToggleSwitch();
        var peer = UIElementAutomationPeer.CreatePeerForElement(toggle);
        Expect(peer != null, "custom toggle created no automation peer");
        Expect(peer!.GetAutomationControlType() == AutomationControlType.CheckBox, "toggle is not exposed as a check-style control");
        var provider = peer.GetPattern(PatternInterface.Toggle) as IToggleProvider;
        Expect(provider != null, "toggle provider missing");
        Expect(provider!.ToggleState == ToggleState.Off, "initial toggle state wrong");
        provider.Toggle();
        Expect(toggle.IsOn && provider.ToggleState == ToggleState.On, "automation Toggle did not switch on");
        provider.Toggle();
        Expect(!toggle.IsOn && provider.ToggleState == ToggleState.Off, "automation Toggle did not switch off");
    }

    private static void DisabledReadingHotkey()
    {
        var config = ConfigManager.Current;
        bool oldEnabled = config.IsEnabled, oldReadingEnabled = config.IsReadingModeEnabled;
        string oldToggle = config.ToggleHotkey, oldReading = config.ReadingModeHotkey, oldTrigger = config.TriggerKey;
        try
        {
            config.IsEnabled = true;
            config.IsReadingModeEnabled = false;
            config.ToggleHotkey = "";
            config.TriggerKey = "";
            config.ReadingModeHotkey = "R";
            var manager = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AutoScrollManager));
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(AutoScrollManager).GetField("_toggleHotkeyMatcher", flags)!.SetValue(manager, new HotkeyMatcher());
            typeof(AutoScrollManager).GetField("_readingHotkeyMatcher", flags)!.SetValue(manager, new HotkeyMatcher());
            var args = new KeyboardEventArgs(0x0100, 0x52, false);
            typeof(AutoScrollManager).GetMethod("OnKeyboardEvent", flags)!.Invoke(manager, new object?[] { null, args });
            Expect(!args.Handled, "disabled reading mode swallowed its shortcut");
        }
        finally
        {
            config.IsEnabled = oldEnabled;
            config.IsReadingModeEnabled = oldReadingEnabled;
            config.ToggleHotkey = oldToggle;
            config.ReadingModeHotkey = oldReading;
            config.TriggerKey = oldTrigger;
        }
    }

    private static void CurveCacheConcurrency()
    {
        var points = new List<CustomCurvePoint>
        {
            new(0, 0), new(0.2, 0.05), new(0.5, 0.35), new(0.8, 0.8), new(1, 1)
        };
        var readers = Enumerable.Range(0, 4).Select(worker => Task.Run(() =>
        {
            for (int i = 0; i < 12000; i++)
            {
                double value = AccelerationCurve.ApplyCurveWithPoints(((i + worker * 3) % 101) / 100.0, points);
                if (!double.IsFinite(value) || value < 0 || value > 1) throw new Exception("concurrent curve read produced invalid value");
            }
        })).ToArray();
        var invalidator = Task.Run(() =>
        {
            for (int i = 0; i < 3000; i++)
            {
                AccelerationCurve.InvalidateCache();
                System.Threading.Thread.Yield();
            }
        });
        Task.WaitAll(readers.Append(invalidator).ToArray());
    }

    private static void OverlayLifecycle()
    {
        if (System.Windows.Application.Current == null)
        {
            var resources = new FlowWheel.App();
            resources.InitializeComponent();
        }
        var overlay = new OverlayWindow();
        bool previous = ConfigManager.Current.BreakSpeedLimit;
        try
        {
            ConfigManager.Current.BreakSpeedLimit = true;
            overlay.SetBreakSpeedIndicator(true);
            Expect(overlay.BreakSpeedScale.HasAnimatedProperties, "break-speed pulse did not start");
            int childrenBefore = overlay.MainCanvas.Children.Count;
            overlay.PlayReleaseRipple(DirectionVector.FromPointer(120, 0));
            Expect(overlay.MainCanvas.Children.Count == childrenBefore + 1, "release ripple was not added");
            overlay.HideAnchor();
            Expect(overlay.MainCanvas.Children.Count == childrenBefore, "release ripple remained on hidden canvas");
            Expect(!overlay.BreakSpeedScale.HasAnimatedProperties, "break-speed pulse still attached after hide");
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            Expect(!(bool)typeof(OverlayWindow).GetField("_renderingSubscribed", flags)!.GetValue(overlay)!, "render subscription still active after hide");
            Expect(!(bool)typeof(OverlayWindow).GetField("_breathingActive", flags)!.GetValue(overlay)!, "breathing storyboard still active after hide");
        }
        finally
        {
            ConfigManager.Current.BreakSpeedLimit = previous;
            overlay.Close();
        }
    }

    private static void SmoothWheelDamperConservation()
    {
        var damperType = typeof(ScrollEngine).Assembly.GetType("FlowWheel.Core.SmoothWheelDamper")!;
        var damper = Activator.CreateInstance(damperType, nonPublic: true)!;
        var enqueue = damperType.GetMethod("Enqueue")!;
        var step = damperType.GetMethod("Step")!;
        var isIdle = damperType.GetProperty("IsIdle")!;
        double position = 0;
        double StepOnce() { int s = (int)step.Invoke(damper, new object[] { 0.008, 300.0 })!; position += s; return s; }

        enqueue.Invoke(damper, new object[] { 120.0 });
        for (int i = 0; i < 18; i++) StepOnce(); // run 144ms so the first notch is ~76% done
        enqueue.Invoke(damper, new object[] { 240.0 }); // rapid follow-up notches arrive mid-ease

        int maxStep = 0;
        int total = (int)position;
        for (int i = 0; i < 1200; i++)
        {
            int s = (int)StepOnce();
            maxStep = Math.Max(maxStep, s);
            total += s;
        }
        Expect(total == 360, $"damper must emit exact input total, emitted {total} of 360");
        Expect(maxStep <= 45, $"late wheel notch caused a burst spike of {maxStep} px in a single 8ms frame");
        Expect((bool)isIdle.GetValue(damper)!, "damper did not settle to idle");
    }

    private static void HotkeyRecordingIsolation()
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var manager = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AutoScrollManager));
        var parse = typeof(AutoScrollManager).GetMethod("ParseTriggerKey", flags)!;
        parse.Invoke(manager, new object[] { "MiddleMouse+Alt" });
        bool altAfterSuffix = (bool)typeof(AutoScrollManager).GetField("_triggerNeedsAlt", flags)!.GetValue(manager)!;
        parse.Invoke(manager, new object[] { "Alt+MiddleMouse" });
        bool altAfterPrefix = (bool)typeof(AutoScrollManager).GetField("_triggerNeedsAlt", flags)!.GetValue(manager)!;
        string baseAfter = (string)typeof(AutoScrollManager).GetField("_triggerBaseKey", flags)!.GetValue(manager)!;
        Expect(altAfterSuffix && altAfterPrefix && baseAfter == "MiddleMouse", "trigger parser depends on modifier token order");

        bool previous = AutoScrollManager.IsRecordingHotkey;
        var config = ConfigManager.Current;
        string oldToggle = config.ToggleHotkey, oldTrigger = config.TriggerKey;
        bool oldEnabled = config.IsEnabled;
        try
        {
            config.ToggleHotkey = "Q";
            config.TriggerKey = "MiddleMouse";
            config.IsEnabled = true;
            AutoScrollManager.IsRecordingHotkey = true;
            var m2 = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AutoScrollManager));
            typeof(AutoScrollManager).GetField("_toggleHotkeyMatcher", flags)!.SetValue(m2, new HotkeyMatcher());
            typeof(AutoScrollManager).GetField("_isEnabled", flags)!.SetValue(m2, true);
            var keyArgs = new KeyboardEventArgs(0x0100, 0x51, false);
            typeof(AutoScrollManager).GetMethod("OnKeyboardEvent", flags)!.Invoke(m2, new object?[] { null, keyArgs });
            var mouseArgs = new MouseEventArgs(NativeMethods.WM_MBUTTONDOWN, new NativeMethods.POINT(), 0);
            typeof(AutoScrollManager).GetMethod("OnMouseEvent", flags)!.Invoke(m2, new object?[] { null, mouseArgs });
            Expect(!keyArgs.Handled && !mouseArgs.Handled, "manager intercepted input while hotkey recording");
            Expect(config.IsEnabled, "recording a mouse button toggled the global enabled switch");
        }
        finally
        {
            AutoScrollManager.IsRecordingHotkey = previous;
            config.ToggleHotkey = oldToggle; config.TriggerKey = oldTrigger; config.IsEnabled = oldEnabled;
        }
    }

    private static void UnownedMiddleReleasePassthrough()
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var manager = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(AutoScrollManager));
        typeof(AutoScrollManager).GetField("_toggleHotkeyMatcher", flags)!.SetValue(manager, new HotkeyMatcher());
        typeof(AutoScrollManager).GetField("_delayLock", flags)!.SetValue(manager, new object());
        typeof(AutoScrollManager).GetField("_isEnabled", flags)!.SetValue(manager, true);

        var config = ConfigManager.Current;
        string oldTrigger = config.TriggerKey, oldMode = config.TriggerMode;
        bool oldDelay = config.DelayStartEnabled;
        try
        {
            config.TriggerKey = "MiddleMouse";
            config.TriggerMode = "Toggle";
            config.DelayStartEnabled = false;
            var handler = typeof(AutoScrollManager).GetMethod("OnMouseEvent", flags)!;
            var unowned = new MouseEventArgs(NativeMethods.WM_MBUTTONUP, new NativeMethods.POINT(), 0);
            handler.Invoke(manager, new object?[] { null, unowned });
            Expect(!unowned.Handled, "unconsumed middle-button UP was swallowed in Toggle mode (would leave app stuck)");

            typeof(AutoScrollManager).GetField("_consumedTriggerMouse", flags)!.SetValue(manager, "MiddleMouse");
            var owned = new MouseEventArgs(NativeMethods.WM_MBUTTONUP, new NativeMethods.POINT(), 0);
            handler.Invoke(manager, new object?[] { null, owned });
            Expect(owned.Handled && (string)typeof(AutoScrollManager).GetField("_consumedTriggerMouse", flags)!.GetValue(manager)! == "",
                "consumed trigger UP was not paired and cleaned");
        }
        finally
        {
            config.TriggerKey = oldTrigger; config.TriggerMode = oldMode; config.DelayStartEnabled = oldDelay;
        }
    }

    private static void SpringPushPhysics()
    {
        var step = typeof(OverlayWindow).GetMethod("StepSpring", BindingFlags.NonPublic | BindingFlags.Static)!;
        double StepAxis(double x, double v, double target, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                object[] args = { x, v, target, 36.0, 0.46, 1.0 / 120.0 };
                step.Invoke(null, args);
                x = (double)args[0]; v = (double)args[1];
            }
            return x;
        }
        // Upward pull (negative screen Y): target must push character upward, overshoot, then settle.
        double targetUp = -14.0;
        double minY = 0;
        double x = 0, v = 0;
        for (int i = 0; i < 120; i++)
        {
            object[] args = { x, v, targetUp, 36.0, 0.46, 1.0 / 120.0 };
            step.Invoke(null, args);
            x = (double)args[0]; v = (double)args[1];
            minY = Math.Min(minY, x);
        }
        Expect(minY < targetUp - 0.3, $"upward push did not overshoot elastically (minY={minY})");
        double settledUp = StepAxis(minY, 0, targetUp, 120);
        Expect(Math.Abs(settledUp - targetUp) < 0.05, "spring failed to settle back to target");

        if (System.Windows.Application.Current == null)
        {
            var resources = new FlowWheel.App();
            resources.InitializeComponent();
        }
        var overlay = new OverlayWindow();
        overlay.UpdateDirection(DirectionVector.FromPointer(0, -120));
        double targetFieldUp = (double)typeof(OverlayWindow).GetField("_targetPushY", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(overlay)!;
        overlay.UpdateDirection(DirectionVector.FromPointer(0, 120));
        double targetFieldDown = (double)typeof(OverlayWindow).GetField("_targetPushY", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(overlay)!;
        overlay.HideAnchor();
        Expect(targetFieldUp < -5 && targetFieldDown > 5, $"direction mapping wrong: up={targetFieldUp}, down={targetFieldDown}");
        overlay.Close();
    }

    private static void PerformanceModes()
    {
        Expect(PerformanceTuning.GetTickRate(PerformanceMode.PowerSaver) == 30, "power saver tick");
        Expect(PerformanceTuning.GetTickRate(PerformanceMode.Balanced) == 60, "balanced tick");
        Expect(PerformanceTuning.GetTickRate(PerformanceMode.HighPerformance) == 120, "high performance tick");
        Expect(PerformanceTuning.GetOverlayFpsCap(PerformanceMode.PowerSaver) == 30, "power saver overlay cap");
        Expect(PerformanceTuning.GetOverlayFpsCap(PerformanceMode.Balanced) == 60, "balanced overlay cap");
        Expect(PerformanceTuning.GetOverlayFpsCap(PerformanceMode.HighPerformance) == 0, "high performance overlay should follow refresh rate");
        Expect(PerformanceTuning.GetSmoothWheelHz(PerformanceMode.PowerSaver) == 60, "power saver smooth wheel rate");
        Expect(PerformanceTuning.GetSmoothWheelHz(PerformanceMode.HighPerformance) == 125, "high performance smooth wheel rate");
    }

    private static void ConfigBackupRoundTrip()
    {
        string path = ConfigManager.ConfigPathOverride ?? throw new Exception("checks are not using an isolated config path");
        string dir = Path.GetDirectoryName(path)!;
        Expect(dir.StartsWith(Path.Combine(Path.GetTempPath(), "FlowWheel.Checks-"), StringComparison.OrdinalIgnoreCase), "refusing to use non-test config directory");

        ConfigManager.Current.Sensitivity = 1.7f;
        ConfigManager.Current.PerformanceMode = PerformanceMode.HighPerformance;
        ConfigManager.Current.TickRate = 120;
        ConfigManager.Current.AppProfiles.Add(new AppProfile { ProcessName = "backupcheck", UseCustomSettings = true, Sensitivity = 2.0f, Deadzone = 33 });
        ConfigManager.Save();

        string exportPath = Path.Combine(dir, "export.json");
        Expect(ConfigManager.ExportTo(exportPath, out string error), "export failed: " + error);
        Expect(File.Exists(exportPath), "export file missing");

        ConfigManager.Current.Sensitivity = 0.2f;
        ConfigManager.Current.PerformanceMode = PerformanceMode.PowerSaver;
        ConfigManager.Current.AppProfiles.Clear();
        ConfigManager.Save();

        Expect(ConfigManager.ImportFrom(exportPath, out error), "import failed: " + error);
        Expect(Math.Abs(ConfigManager.Current.Sensitivity - 1.7f) < 0.001f, "import did not restore sensitivity");
        Expect(ConfigManager.Current.PerformanceMode == PerformanceMode.HighPerformance && ConfigManager.Current.TickRate == 120, "import did not restore performance mode");
        Expect(ConfigManager.Current.AppProfiles.Exists(p => p.ProcessName == "backupcheck" && Math.Abs(p.Sensitivity - 2.0f) < 0.001f), "import lost per-app profile");
        Expect(File.Exists(path + ".bak"), "import did not back up the previous config");

        string badPath = Path.Combine(dir, "broken.json");
        File.WriteAllText(badPath, "{ not valid json");
        float before = ConfigManager.Current.Sensitivity;
        Expect(!ConfigManager.ImportFrom(badPath, out _), "malformed config was accepted");
        Expect(Math.Abs(ConfigManager.Current.Sensitivity - before) < 0.001f, "failed import must not change current config");

        Expect(ConfigManager.ResetAllToDefaults(out error), "reset failed: " + error);
        Expect(Math.Abs(ConfigManager.Current.Sensitivity - 0.8f) < 0.001f && ConfigManager.Current.PerformanceMode == PerformanceMode.Balanced, "reset did not restore defaults");
        Expect(File.Exists(path + ".bak"), "reset did not keep a recovery backup");
    }

    private static void CurvePchip()
    {
        var points = new List<CustomCurvePoint>
        {
            new(0, 0), new(0.2, 0.05), new(0.5, 0.35), new(0.8, 0.8), new(1, 1)
        };
        double previous = -1;
        for (int i = 0; i <= 200; i++)
        {
            double y = AccelerationCurve.ApplyCurveWithPoints(i / 200.0, points);
            Expect(double.IsFinite(y) && y >= 0 && y <= 1, "monotone curve left [0,1]");
            Expect(y >= previous - 1e-9, "monotone control points produced decreasing output");
            previous = y;
        }
        foreach (var p in points)
            Expect(Math.Abs(AccelerationCurve.ApplyCurveWithPoints(p.X, points) - p.Y) < 1e-9, "curve misses a control point");

        // Old per-segment smoothstep flattened every control point (zero slope); PCHIP must keep moving.
        double nearMid = AccelerationCurve.ApplyCurveWithPoints(0.51, points) - AccelerationCurve.ApplyCurveWithPoints(0.50, points);
        Expect(nearMid > 0.008, $"custom curve still has a flat spot at a control point ({nearMid:F5})");
        double leftKink = AccelerationCurve.ApplyCurveWithPoints(0.5001, points) - AccelerationCurve.ApplyCurveWithPoints(0.5, points);
        double rightKink = AccelerationCurve.ApplyCurveWithPoints(0.5, points) - AccelerationCurve.ApplyCurveWithPoints(0.4999, points);
        Expect(Math.Abs(leftKink - rightKink) < 5e-4, "curve tangent jumps at a control point");

        Expect(Math.Abs(AccelerationCurve.ApplyCurveWithPoints(0.3, new List<CustomCurvePoint> { new(0, 0), new(1, 1) }) - 0.3) < 1e-9,
            "two-point custom curve should stay linear");
        var wavy = new List<CustomCurvePoint> { new(0, 0), new(0.3, 0.9), new(0.6, 0.1), new(1, 1) };
        for (int i = 0; i <= 100; i++)
        {
            double y = AccelerationCurve.ApplyCurveWithPoints(i / 100.0, wavy);
            Expect(double.IsFinite(y) && y >= 0 && y <= 1, "non-monotonic curve produced an invalid value");
        }
    }

    private static void FeelPresetsWork()
    {
        var presets = new[]
        {
            (FeelPreset.Gentle, 0.6f, AccelerationCurveType.Sigmoid, 4.5),
            (FeelPreset.Balanced, 0.8f, AccelerationCurveType.Linear, 5.0),
            (FeelPreset.Swift, 1.2f, AccelerationCurveType.Logarithmic, 6.5),
            (FeelPreset.Precise, 0.7f, AccelerationCurveType.Sigmoid, 7.5)
        };
        foreach (var (preset, sensitivity, curve, friction) in presets)
        {
            var config = new AppConfig
            {
                Language = "zh-CN",
                InvertVerticalScroll = true,
                InvertHorizontalScroll = true,
                IsSyncScrollEnabled = true,
                ReadingModeSpeed = 77,
                ReadingModeSpeedStep = 35,
                AppProfiles = { new AppProfile { ProcessName = "keepme", UseCustomSettings = true } }
            };
            FeelPresetCatalog.Apply(config, preset);
            config.Normalize();
            Expect(Math.Abs(config.Sensitivity - sensitivity) < 1e-4f, $"{preset} sensitivity wrong");
            Expect(config.AccelerationCurve == curve, $"{preset} curve type wrong");
            Expect(Math.Abs(config.Friction - friction) < 1e-6, $"{preset} friction wrong");
            Expect(!config.UseIndependentSensitivity && !config.UseIndependentDeadzone, $"{preset} left independent-axis mode enabled");
            Expect(config.MaxScrollSpeed >= 500 && config.MaxScrollSpeed <= 2000, $"{preset} max speed outside normal slider range");
            Expect(config.Language == "zh-CN" && config.InvertVerticalScroll && config.InvertHorizontalScroll
                && config.IsSyncScrollEnabled && Math.Abs(config.ReadingModeSpeed - 77) < 1e-4f
                && Math.Abs(config.ReadingModeSpeedStep - 35) < 1e-4f
                && config.AppProfiles.Exists(p => p.ProcessName == "keepme"), $"{preset} touched unrelated settings");
            double output = AccelerationCurve.ApplyCurve(0.5, config.AccelerationCurve, config);
            Expect(double.IsFinite(output) && output >= 0 && output <= 1, $"{preset} curve output invalid");
        }
    }

    private static void InvertedEngineDirections()
    {
        var engine = new ScrollEngine();
        engine.ApplyConfig(new AppConfig
        {
            SoftStartRange = 0,
            InvertVerticalScroll = true,
            InvertHorizontalScroll = true
        });
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(ScrollEngine).GetProperty("CurrentState")!.SetValue(engine, ScrollState.Dragging);
        var originField = typeof(ScrollEngine).GetField("_origin", flags)!;
        var currentField = typeof(ScrollEngine).GetField("_current", flags)!;
        var calc = typeof(ScrollEngine).GetMethod("CalculateSpeed", flags)!;
        var vField = typeof(ScrollEngine).GetField("_currentSpeed", flags)!;
        var hField = typeof(ScrollEngine).GetField("_currentHSpeed", flags)!;
        (double v, double h) At(int dx, int dy)
        {
            originField.SetValue(engine, new NativeMethods.POINT { x = 0, y = 0 });
            currentField.SetValue(engine, new NativeMethods.POINT { x = dx, y = dy });
            calc.Invoke(engine, null);
            return ((double)vField.GetValue(engine)!, (double)hField.GetValue(engine)!);
        }
        var down = At(0, 100); Expect(down.v > 1 && down.h == 0, "inverted down should emit positive vertical wheel");
        var up = At(0, -100); Expect(up.v < -1 && up.h == 0, "inverted up should emit negative vertical wheel");
        var right = At(100, 0); Expect(right.h < -1 && right.v == 0, "inverted right should emit negative horizontal wheel");
        var left = At(-100, 0); Expect(left.h > 1 && left.v == 0, "inverted left should emit positive horizontal wheel");
        var mostlyHorizontal = At(100, 30); Expect(mostlyHorizontal.v == 0 && mostlyHorizontal.h < -1, "inversion broke axis lock");
    }

    private static void NewConfigFields()
    {
        var config = new AppConfig
        {
            ReadingModeSpeedStep = float.NaN,
            InvertVerticalScroll = true,
            InvertHorizontalScroll = true,
            DisableInFullscreen = true
        };
        config.Normalize();
        Expect(Math.Abs(config.ReadingModeSpeedStep - 20f) < 1e-4f, "NaN reading speed step did not fall back to 20");
        config.ReadingModeSpeedStep = 999;
        config.Normalize();
        Expect(Math.Abs(config.ReadingModeSpeedStep - 100f) < 1e-4f, "reading speed step upper clamp wrong");
        config.ReadingModeSpeedStep = -5;
        config.Normalize();
        Expect(Math.Abs(config.ReadingModeSpeedStep - 5f) < 1e-4f, "reading speed step lower clamp wrong");

        string path = ConfigManager.ConfigPathOverride ?? throw new Exception("checks are not using an isolated config path");
        string dir = Path.GetDirectoryName(path)!;
        Expect(dir.StartsWith(Path.Combine(Path.GetTempPath(), "FlowWheel.Checks-"), StringComparison.OrdinalIgnoreCase), "refusing to write outside test directory");
        var c = ConfigManager.Current;
        c.ReadingModeSpeedStep = 35;
        c.InvertVerticalScroll = true;
        c.InvertHorizontalScroll = true;
        c.DisableInFullscreen = true;
        ConfigManager.Save();
        string export = Path.Combine(dir, "new-fields.json");
        Expect(ConfigManager.ExportTo(export, out string error), "export failed: " + error);
        c.ReadingModeSpeedStep = 20;
        c.InvertVerticalScroll = c.InvertHorizontalScroll = c.DisableInFullscreen = false;
        Expect(ConfigManager.ImportFrom(export, out error), "import failed: " + error);
        Expect(Math.Abs(c.ReadingModeSpeedStep - 35) < 1e-4f && c.InvertVerticalScroll && c.InvertHorizontalScroll && c.DisableInFullscreen,
            "new config fields did not survive export/import");
        var wm = new WindowManager();
        _ = wm.IsForegroundFullscreen(); // must stay safe on the interactive test desktop
        c.InvertVerticalScroll = c.InvertHorizontalScroll = c.DisableInFullscreen = false;
        c.ReadingModeSpeedStep = 20;
        ConfigManager.Save();
    }

    private static void UpdateNotesFlowDocument()
    {
        if (System.Windows.Application.Current == null)
        {
            var resources = new FlowWheel.App();
            resources.InitializeComponent();
        }
        var result = new UpdateManager.UpdateCheckResult
        {
            HasUpdate = true,
            LatestTag = "v9.9.9",
            LatestVersion = new Version(9, 9, 9),
            CurrentVersion = new Version(1, 8, 3),
            ReleaseNotes = "# 标题\n\n## 新增\n- 第一项\n- 第二项 with `code`\n\n> 引用\n\n```cpp\nint x = 1;\n```\n\n[GitHub](https://github.com/humanfirework/FlowWheel)\n\n| A | B |\n|---|---|\n| 1 | 2 |"
        };
        var window = new UpdateWindow(result);
        var build = typeof(UpdateWindow).GetMethod("BuildFlowDocument", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var document = (System.Windows.Documents.FlowDocument)build.Invoke(window, new object[] { result.ReleaseNotes, true })!;
        string text = new System.Windows.Documents.TextRange(document.ContentStart, document.ContentEnd).Text;
        Expect(text.Contains("标题") && text.Contains("第一项") && text.Contains("code")
            && text.Contains("GitHub") && text.Contains("引用"), "native notes lost markdown content: " + text);
        Expect(document.Blocks.Count >= 4, "native notes produced too few blocks");

        string hostile = "<script>alert(1)</script>\n\n[bad](javascript:alert(1))\n\nplain text survives";
        var safe = (System.Windows.Documents.FlowDocument)build.Invoke(window, new object[] { hostile, false })!;
        string safeText = new System.Windows.Documents.TextRange(safe.ContentStart, safe.ContentEnd).Text;
        Expect(safeText.Contains("plain text survives"), "malformed/hostile notes lost readable content");
        Expect(!safeText.Contains("javascript:"), "unsafe link URL leaked into document");
    }

    private static void BrandMarkVector()
    {
        foreach (int size in new[] { 76, 34 })
        {
            var mark = new FlowWheelMark { Width = size, Height = size };
            mark.Measure(new System.Windows.Size(size, size));
            mark.Arrange(new System.Windows.Rect(0, 0, size, size));
            mark.UpdateLayout();
            var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(size, size, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            rtb.Render(mark);
            byte[] pixels = new byte[size * size * 4];
            rtb.CopyPixels(pixels, size * 4, 0);
            Expect(pixels[3] < 10, $"vector mark corner should be transparent at {size}px");
            int opaque = 0;
            for (int i = 3; i < pixels.Length; i += 4)
                if (pixels[i] > 200) opaque++;
            Expect(opaque > size * size / 2, $"vector mark did not render at {size}px");
        }
    }

    private static void LazyOverlayAndEscStop()
    {
        var cfg = ConfigManager.Current;
        bool oldEnabled = cfg.IsEnabled;
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;

        var windowManager = new WindowManager();
        var engine = new ScrollEngine();
        var mouse = new MouseHook();
        var keyboard = new KeyboardHook();
        using var manager = new AutoScrollManager(mouse, keyboard, engine, windowManager);
        try
        {
            // Startup must not have paid for the full-screen transparent overlay.
            var overlayField = typeof(AutoScrollManager).GetField("_overlay", flags)!;
            Expect(overlayField.GetValue(manager) == null, "overlay was created eagerly at startup");

            // First use creates it on the UI thread, and a second call reuses the instance.
            var ensure = typeof(AutoScrollManager).GetMethod("EnsureOverlay", flags)!;
            var created = ensure.Invoke(manager, null) as OverlayWindow;
            Expect(created != null && ReferenceEquals(created, ensure.Invoke(manager, null)),
                "lazy overlay was not created/reused on the UI thread");

            // Esc stops an active scroll but must not swallow the key from the foreground app.
            cfg.IsEnabled = true;
            typeof(AutoScrollManager).GetField("_isEnabled", flags)!.SetValue(manager, true);
            typeof(AutoScrollManager).GetField("_isActive", flags)!.SetValue(manager, true);
            var handler = typeof(AutoScrollManager).GetMethod("OnKeyboardEvent", flags)!;
            var args = new KeyboardEventArgs(0x0100, 0x1B);
            handler.Invoke(manager, new object?[] { null, args });
            Expect(!args.Handled, "Esc was swallowed from the foreground app");
            Expect(!(bool)typeof(AutoScrollManager).GetField("_isActive", flags)!.GetValue(manager)!,
                "Esc did not stop active scrolling");
        }
        finally
        {
            mouse.Dispose();
            keyboard.Dispose();
            cfg.IsEnabled = oldEnabled;
        }
    }

    private static void PerAppSmoothWheelExclusion()
    {
        var cfg = ConfigManager.Current;
        const string name = "flowwheel-test-profile";
        cfg.AppProfiles.RemoveAll(p => p.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase));
        cfg.AppProfiles.Add(new AppProfile
        {
            ProcessName = name,
            UseCustomSettings = true,
            Sensitivity = 1.1f,
            Deadzone = 22,
            DisableSmoothWheel = true
        });
        ConfigManager.Save();
        string export = Path.Combine(Path.GetTempPath(), "FlowWheel.Checks-profile-" + Environment.ProcessId + ".json");
        try
        {
            Expect(ConfigManager.ExportTo(export, out string error), "profile export failed: " + error);
            cfg.AppProfiles.RemoveAll(p => p.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase));
            Expect(ConfigManager.ImportFrom(export, out error), "profile import failed: " + error);
            var restored = cfg.AppProfiles.FirstOrDefault(p => p.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase));
            Expect(restored != null && restored.DisableSmoothWheel
                && Math.Abs(restored.Sensitivity - 1.1f) < 1e-4 && restored.Deadzone == 22,
                "per-app smooth-wheel exclusion did not survive export/import");
        }
        finally
        {
            cfg.AppProfiles.RemoveAll(p => p.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase));
            ConfigManager.Save();
            try { File.Delete(export); } catch { }
        }
    }

    private static void StopOnReleaseBehavior()
    {
        // Off by default: existing configs and the old glide-on-release behaviour stay intact.
        var fresh = new AppConfig();
        Expect(!fresh.StopOnRelease, "stop-on-release should default to off");
        fresh.StopOnRelease = true;
        fresh.Normalize();
        Expect(fresh.StopOnRelease, "stop-on-release flag was lost during normalization");

        string path = ConfigManager.ConfigPathOverride ?? throw new Exception("checks are not using an isolated config path");
        string dir = Path.GetDirectoryName(path)!;
        Expect(dir.StartsWith(Path.Combine(Path.GetTempPath(), "FlowWheel.Checks-"), StringComparison.OrdinalIgnoreCase),
            "refusing to write outside test directory");
        var c = ConfigManager.Current;
        c.StopOnRelease = true;
        ConfigManager.Save();
        string export = Path.Combine(dir, "stop-on-release.json");
        Expect(ConfigManager.ExportTo(export, out string error), "export failed: " + error);
        c.StopOnRelease = false;
        Expect(ConfigManager.ImportFrom(export, out error), "import failed: " + error);
        Expect(c.StopOnRelease, "stop-on-release flag did not survive export/import");
        c.StopOnRelease = false;
        ConfigManager.Save();

        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var stateProp = typeof(ScrollEngine).GetProperty("CurrentState")!;
        var runningField = typeof(ScrollEngine).GetField("_isRunning", flags)!;
        var pushSample = typeof(ScrollEngine).GetMethod("PushVelocitySample", flags)!;

        ScrollEngine PrepareFlick()
        {
            var engine = new ScrollEngine();
            engine.ApplyConfig(new AppConfig { SoftStartRange = 0 });
            stateProp.SetValue(engine, ScrollState.Dragging);
            runningField.SetValue(engine, true);
            long now = Stopwatch.GetTimestamp();
            long freq = Stopwatch.Frequency;
            pushSample.Invoke(engine, new object[] { new NativeMethods.POINT { x = 0, y = 0 }, now - freq / 50 });
            pushSample.Invoke(engine, new object[] { new NativeMethods.POINT { x = 0, y = 120 }, now });
            return engine;
        }

        var immediate = PrepareFlick();
        int stopped = 0, inertia = 0;
        immediate.Stopped += (_, _) => stopped++;
        immediate.InertiaReleased += (_, _) => inertia++;
        immediate.ReleaseDrag(stopImmediately: true);
        Expect(immediate.CurrentState == ScrollState.Idle && stopped == 1 && inertia == 0,
            "immediate release did not stop without inertia");

        var glide = PrepareFlick();
        int stopped2 = 0, inertia2 = 0;
        glide.Stopped += (_, _) => stopped2++;
        glide.InertiaReleased += (_, _) => inertia2++;
        glide.ReleaseDrag();
        Expect(glide.CurrentState == ScrollState.InertialScrolling && inertia2 == 1 && stopped2 == 0,
            "default release no longer glides with inertia");
        glide.Stop();
    }

    private static void HookEventArgsReuse()
    {
        var mouse = new MouseHook();
        var keyboard = new KeyboardHook();
        try
        {
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var mouseCallback = typeof(MouseHook).GetMethod("HookCallback", flags)!;
            var keyboardCallback = typeof(KeyboardHook).GetMethod("HookCallback", flags)!;

            var mouseSeen = new List<MouseEventArgs>();
            int secondHandled = -1;
            mouse.MouseEvent += (_, e) =>
            {
                mouseSeen.Add(e);
                if (mouseSeen.Count == 1) e.Handled = true;
                else secondHandled = e.Handled ? 1 : 0;
            };
            var ms = new NativeMethods.MSLLHOOKSTRUCT { pt = new NativeMethods.POINT { x = 12, y = 34 } };
            IntPtr msPtr = Marshal.AllocHGlobal(Marshal.SizeOf<NativeMethods.MSLLHOOKSTRUCT>());
            try
            {
                Marshal.StructureToPtr(ms, msPtr, false);
                mouseCallback.Invoke(mouse, new object[] { 0, (IntPtr)NativeMethods.WM_MOUSEMOVE, msPtr });
                ms.pt = new NativeMethods.POINT { x = 56, y = 78 };
                Marshal.StructureToPtr(ms, msPtr, false);
                mouseCallback.Invoke(mouse, new object[] { 0, (IntPtr)NativeMethods.WM_MOUSEMOVE, msPtr });
            }
            finally
            {
                Marshal.FreeHGlobal(msPtr);
            }
            Expect(mouseSeen.Count == 2 && ReferenceEquals(mouseSeen[0], mouseSeen[1]),
                "mouse hook allocated a new event args per callback");
            Expect(mouseSeen[1].Point.x == 56 && mouseSeen[1].Point.y == 78 && secondHandled == 0,
                "reused mouse args leaked Handled state or stale coordinates");

            var keySeen = new List<KeyboardEventArgs>();
            int secondKeyHandled = -1;
            keyboard.KeyboardEvent += (_, e) =>
            {
                keySeen.Add(e);
                if (keySeen.Count == 1) e.Handled = true;
                else secondKeyHandled = e.Handled ? 1 : 0;
            };
            var ks = new NativeMethods.KBDLLHOOKSTRUCT { vkCode = (uint)'A' };
            IntPtr ksPtr = Marshal.AllocHGlobal(Marshal.SizeOf<NativeMethods.KBDLLHOOKSTRUCT>());
            try
            {
                Marshal.StructureToPtr(ks, ksPtr, false);
                keyboardCallback.Invoke(keyboard, new object[] { 0, (IntPtr)NativeMethods.WM_KEYDOWN, ksPtr });
                ks.vkCode = (uint)'B';
                Marshal.StructureToPtr(ks, ksPtr, false);
                keyboardCallback.Invoke(keyboard, new object[] { 0, (IntPtr)NativeMethods.WM_KEYDOWN, ksPtr });
            }
            finally
            {
                Marshal.FreeHGlobal(ksPtr);
            }
            Expect(keySeen.Count == 2 && ReferenceEquals(keySeen[0], keySeen[1]),
                "keyboard hook allocated a new event args per callback");
            Expect(keySeen[1].VkCode == 'B' && secondKeyHandled == 0,
                "reused keyboard args leaked Handled state or stale virtual key");
        }
        finally
        {
            mouse.Dispose();
            keyboard.Dispose();
        }
    }

    private static void UpdatePackagePipeline()
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), "FlowWheel.Checks-update-" + Environment.ProcessId);
        if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        Directory.CreateDirectory(tempRoot);
        try
        {
            string zipPath = Path.Combine(tempRoot, "FlowWheel-Windows-x64.zip");
            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                void Add(string name, byte[] bytes)
                {
                    var entry = archive.CreateEntry(name);
                    using var s = entry.Open();
                    s.Write(bytes, 0, bytes.Length);
                }
                Add("FlowWheel.exe", new byte[] { 0x4D, 0x5A, 0x00, 0x01, 0x02, 0x03 });
                Add("app.ico", new byte[] { 0x00, 0x00, 0x01, 0x00 });
                Add("README.txt", new byte[] { 0x68, 0x69 });
                Add("..\\evil.txt", new byte[] { 0x6E, 0x6F });
            }

            string hex = UpdateManager.ComputeSha256Hex(zipPath);
            Expect(hex.Length == 64 && hex.All(c => "0123456789abcdef".Contains(c)), "sha256 hex format wrong");
            Expect(UpdateManager.VerifySha256(zipPath, "sha256:" + hex.ToUpperInvariant(), out string actual) && actual == hex,
                "valid GitHub sha256 digest was rejected");
            Expect(!UpdateManager.VerifySha256(zipPath, "sha256:" + new string('0', 64), out _), "mismatched digest accepted");
            Expect(!UpdateManager.VerifySha256(zipPath, "md5:abc", out _), "malformed digest accepted");

            string updateRoot = Path.Combine(tempRoot, "update-root");
            var staged = UpdateManager.StageUpdate(zipPath, updateRoot, new Version(9, 9, 9));
            Expect(staged.StagingDirectory == Path.Combine(updateRoot, "staged"), "staging directory wrong");
            Expect(File.Exists(Path.Combine(staged.StagingDirectory, "FlowWheel.exe")), "FlowWheel.exe was not staged");
            Expect(File.Exists(Path.Combine(staged.StagingDirectory, "app.ico")), "app.ico was not staged");
            Expect(!File.Exists(Path.Combine(staged.StagingDirectory, "README.txt")), "unexpected archive entry was extracted");
            Expect(!File.Exists(Path.Combine(tempRoot, "evil.txt")) && !File.Exists(Path.Combine(updateRoot, "evil.txt")),
                "crafted archive path escaped staging");

            string badZip = Path.Combine(tempRoot, "bad.zip");
            using (var archive = ZipFile.Open(badZip, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("app.ico");
                using var s = entry.Open();
                s.WriteByte(1);
            }
            bool rejected = false;
            try { UpdateManager.StageUpdate(badZip, updateRoot); }
            catch (InvalidDataException) { rejected = true; }
            Expect(rejected, "package without FlowWheel.exe was accepted");

            var cfg = ConfigManager.Current;
            string oldSkipped = cfg.SkippedUpdateTag;
            cfg.SkippedUpdateTag = "v9.9.9";
            ConfigManager.Save();
            string export = Path.Combine(tempRoot, "config-export.json");
            Expect(ConfigManager.ExportTo(export, out string error), "export failed: " + error);
            cfg.SkippedUpdateTag = "";
            Expect(ConfigManager.ImportFrom(export, out error), "import failed: " + error);
            Expect(cfg.SkippedUpdateTag == "v9.9.9", "skipped update tag was not persisted");
            cfg.SkippedUpdateTag = oldSkipped;
            ConfigManager.Save();

            var nullTag = new AppConfig { SkippedUpdateTag = null!, LatestAvailableUpdateTag = null! };
            nullTag.Normalize();
            Expect(nullTag.SkippedUpdateTag == "" && nullTag.LatestAvailableUpdateTag == "", "null update tags were not normalized");
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true); } catch { }
        }
    }

    private static void UpdateInstallHelper()
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), "FlowWheel.Checks-install-" + Environment.ProcessId);
        if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        Directory.CreateDirectory(tempRoot);
        try
        {
            var staged = new StagedUpdate
            {
                StagingDirectory = Path.Combine(tempRoot, "it's staged"),
                InstallDirectory = Path.Combine(tempRoot, "install dir"),
                UpdateRoot = Path.Combine(tempRoot, "updates"),
                VersionTag = "v9.9.9"
            };
            Directory.CreateDirectory(staged.InstallDirectory);
            Expect(UpdateInstaller.TryEnsureDirectoryWritable(staged.InstallDirectory, out string probeError),
                "writable folder probe failed: " + probeError);
            Expect(!UpdateInstaller.TryEnsureDirectoryWritable(Path.Combine(tempRoot, "missing", "nested"), out _),
                "non-existent folder reported writable");
            Expect(!UpdateInstaller.TryEnsureDirectoryWritable("", out _), "empty folder reported writable");
            Expect(Directory.Exists(UpdateInstaller.GetInstallDirectory()), "install directory does not exist");

            string script = UpdateInstaller.BuildApplyScript(staged, 4242);
            Expect(script.Contains("$targetPid = 4242"), "script lost the target process id");
            Expect(script.Contains("it''s staged'"), "script did not escape single quotes in paths");
            Expect(script.Contains("Copy-Item -LiteralPath $exeSrc -Destination $exeDst -Force"), "script lost the copy step");
            Expect(script.Contains("Start-Process -FilePath $exeDst"), "script lost the relaunch step");
            Expect(script.Contains("Remove-Item -LiteralPath $updateRoot"), "script lost update cleanup");

            string updatesBase = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FlowWheel", "Updates");
            string root = UpdateInstaller.GetUpdateRoot("v9.9.9");
            Expect(root == Path.Combine(updatesBase, "v9.9.9"), "update root path wrong: " + root);
            string sanitized = UpdateInstaller.GetUpdateRoot("..\\..\\bad/tag:");
            Expect(sanitized.StartsWith(updatesBase + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase),
                "tag traversal escaped update root: " + sanitized);
            Expect(!sanitized.Contains(".."), "traversal dots survived tag sanitization: " + sanitized);
        }
        finally
        {
            try { Directory.Delete(tempRoot, true); } catch { }
        }
    }

    private static void UpdateWindowStates()
    {
        if (System.Windows.Application.Current == null)
        {
            var resources = new FlowWheel.App();
            resources.InitializeComponent();
        }
        var result = new UpdateManager.UpdateCheckResult
        {
            HasUpdate = true,
            LatestTag = "v9.9.9",
            LatestVersion = new Version(9, 9, 9),
            CurrentVersion = new Version(1, 9, 3),
            AssetName = "FlowWheel-Windows-x64.zip",
            AssetSize = 79_447_351,
            AssetDigest = "sha256:" + new string('a', 64),
            AssetDownloadUrl = "https://github.com/humanfirework/FlowWheel/releases/download/v9.9.9/FlowWheel-Windows-x64.zip",
            ReleaseNotes = "notes"
        };
        var window = new UpdateWindow(result);
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var applyState = typeof(UpdateWindow).GetMethod("ApplyState", flags)!;
        var stateType = typeof(UpdateWindow).GetNestedType("UpdateUiState", BindingFlags.NonPublic)!;
        void SetState(string name, string? message = null) =>
            applyState.Invoke(window, new object?[] { Enum.Parse(stateType, name), message });

        var skip = (System.Windows.Controls.Button)window.FindName("SkipButton")!;
        var later = (System.Windows.Controls.Button)window.FindName("LaterButton")!;
        var update = (System.Windows.Controls.Button)window.FindName("UpdateButton")!;
        var cancel = (System.Windows.Controls.Button)window.FindName("CancelButton")!;
        var release = (System.Windows.Controls.Button)window.FindName("ReleasePageButton")!;
        var progressPanel = (System.Windows.Controls.StackPanel)window.FindName("ProgressPanel")!;
        var status = (System.Windows.Controls.TextBlock)window.FindName("StatusText")!;
        var detail = (System.Windows.Controls.TextBlock)window.FindName("ProgressDetailText")!;
        const System.Windows.Visibility Vis = System.Windows.Visibility.Visible;
        const System.Windows.Visibility Hid = System.Windows.Visibility.Collapsed;

        SetState("Idle");
        Expect(skip.Visibility == Vis && later.Visibility == Vis
            && update.Visibility == Vis && cancel.Visibility == Hid
            && progressPanel.Visibility == Hid, "idle update dialog actions wrong");

        SetState("Downloading");
        var onProgress = typeof(UpdateWindow).GetMethod("OnDownloadProgress", flags)!;
        onProgress.Invoke(window, new object[] { new UpdateManager.UpdateDownloadProgress(40_000_000, 80_000_000, 2_500_000) });
        Expect(cancel.Visibility == Vis && skip.Visibility == Hid
            && update.Visibility == Hid, "downloading state did not swap to cancel action");
        Expect(status.Text.Contains("50%"), "progress percentage missing from status: " + status.Text);
        Expect(detail.Text.Contains("MB"), "progress detail missing: " + detail.Text);

        SetState("Failed", "boom");
        Expect(status.Text.Contains("boom") && release.Visibility == Vis
            && update.Visibility == Vis, "failed state did not expose retry / release page actions");
    }
}
