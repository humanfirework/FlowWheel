using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace FlowWheel.Core
{
    public class WindowManager
    {
        private readonly Dictionary<string, AppProfile> _appProfiles;
        // _appProfiles is read on the low-level hook thread and mutated from Settings UI;
        // unsynchronized Dictionary access can corrupt buckets or spin the hook thread.
        private readonly object _profileLock = new();

        private readonly Dictionary<uint, (string name, DateTime timestamp)> _pidCache = new();
        private readonly object _cacheLock = new();
        private IntPtr _fullscreenHwnd;
        private DateTime _fullscreenCheckedAt = DateTime.MinValue;
        private bool _fullscreenCached;

        public WindowManager()
        {
            // Initial load of config
            _appProfiles = new Dictionary<string, AppProfile>(StringComparer.OrdinalIgnoreCase);
            SyncProfiles();
        }

        public void SyncProfiles()
        {
            lock (_profileLock)
            {
                _appProfiles.Clear();
                foreach (var item in ConfigManager.Current.AppProfiles.ToArray())
                {
                    if (!string.IsNullOrWhiteSpace(item.ProcessName))
                        _appProfiles[item.ProcessName] = item;
                }
            }
        }

        public void AddProfile(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName)) return;
            bool added = false;
            lock (_profileLock)
            {
                if (!_appProfiles.ContainsKey(processName))
                {
                    var profile = new AppProfile { ProcessName = processName };
                    _appProfiles.Add(processName, profile);
                    lock (ConfigManager.SaveSyncRoot) ConfigManager.Current.AppProfiles.Add(profile);
                    added = true;
                }
            }
            if (added) ConfigManager.Save();
        }

        public void RemoveProfile(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName)) return;
            bool removed = false;
            lock (_profileLock)
            {
                if (_appProfiles.Remove(processName))
                {
                    lock (ConfigManager.SaveSyncRoot)
                        ConfigManager.Current.AppProfiles.RemoveAll(p => p.ProcessName.Equals(processName, StringComparison.OrdinalIgnoreCase));
                    removed = true;
                }
            }
            if (removed) ConfigManager.Save();
        }

        public AppProfile? GetProfile(string processName)
        {
            if (string.IsNullOrEmpty(processName)) return null;
            lock (_profileLock)
            {
                if (_appProfiles.TryGetValue(processName, out var profile))
                {
                    return profile;
                }
            }
            return null;
        }

        // Returns true if blocked (Blacklist mode) or NOT allowed (Whitelist mode)
        // Returns the active profile if any (for settings override)
        public (bool isBlocked, AppProfile? profile) CheckProcessState(NativeMethods.POINT pt)
        {
            IntPtr hWnd = NativeMethods.WindowFromPoint(pt);
            if (hWnd == IntPtr.Zero) return (false, null);

            // Use root window to avoid child-window mismatches (e.g. browser tabs, IME windows)
            IntPtr rootHwnd = NativeMethods.GetAncestor(hWnd, NativeMethods.GA_ROOT);
            if (rootHwnd != IntPtr.Zero)
                hWnd = rootHwnd;

            // Filter out invisible windows (e.g. cloaked UWP windows, background shells)
            if (!NativeMethods.IsWindowVisible(hWnd))
                return (false, null);

            // Ignore tool windows / no-activate utility windows (e.g. on-screen keyboards)
            IntPtr exStyle = (IntPtr)NativeMethods.GetWindowLong(hWnd, NativeMethods.GWL_EXSTYLE);
            if (((uint)exStyle.ToInt64() & NativeMethods.WS_EX_TOOLWINDOW) == NativeMethods.WS_EX_TOOLWINDOW)
                return (false, null);

            NativeMethods.GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == 0) return (false, null);

            string? processName = GetProcessName(pid);
            
            if (string.IsNullOrEmpty(processName)) return (false, null);

            var profile = GetProfile(processName);
            bool exists = profile != null;

            // FlowWheel itself should never be treated as a target window; ignore self in both modes
            if (processName.Equals("flowwheel", StringComparison.OrdinalIgnoreCase))
                return (true, null);

            if (ConfigManager.Current.IsWhitelistMode)
            {
                return (!exists, profile);
            }
            else
            {
                // In blacklist mode a profile with custom settings is an explicit
                // allow-with-overrides exception; otherwise it would be impossible to
                // use per-app settings for any allowed app in the default mode.
                bool isBlocked = exists && profile?.UseCustomSettings != true;
                return (isBlocked, profile);
            }
        }

        // Legacy wrapper
        public bool IsBlacklisted(NativeMethods.POINT pt)
        {
            return CheckProcessState(pt).isBlocked;
        }

        /// <summary>
        /// True when the current foreground application window covers its whole monitor
        /// (exclusive or borderless fullscreen games, fullscreen video, presentations).
        /// Shell/desktop windows are deliberately ignored so the desktop never counts as fullscreen.
        /// </summary>
        public bool IsForegroundFullscreen()
        {
            try
            {
                IntPtr hwnd = NativeMethods.GetForegroundWindow();
                if (hwnd == IntPtr.Zero) return false;
                IntPtr root = NativeMethods.GetAncestor(hwnd, NativeMethods.GA_ROOT);
                if (root != IntPtr.Zero) hwnd = root;

                var now = DateTime.UtcNow;
                lock (_cacheLock)
                {
                    // Smoothed wheel / hook callbacks can run at high rate; the foreground
                    // window identity plus a short TTL keeps the Win32 probes off the hot path.
                    if (hwnd == _fullscreenHwnd && (now - _fullscreenCheckedAt).TotalMilliseconds < 150)
                        return _fullscreenCached;
                }

                bool result = ComputeWindowFullscreen(hwnd);
                lock (_cacheLock)
                {
                    _fullscreenHwnd = hwnd;
                    _fullscreenCheckedAt = now;
                    _fullscreenCached = result;
                }
                return result;
            }
            catch
            {
                return false;
            }
        }

        private static bool ComputeWindowFullscreen(IntPtr hwnd)
        {
            var className = new StringBuilder(64);
            if (NativeMethods.GetClassName(hwnd, className, className.Capacity) > 0)
            {
                string cls = className.ToString();
                if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
                    return false;
            }

            if (!NativeMethods.GetWindowRect(hwnd, out NativeMethods.RECT rect)) return false;
            IntPtr monitor = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero) return false;

            var info = new NativeMethods.MONITORINFO
            {
                cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>()
            };
            if (!NativeMethods.GetMonitorInfo(monitor, ref info)) return false;

            const int tolerance = 1;
            NativeMethods.RECT screen = info.rcMonitor;
            return rect.Left <= screen.Left + tolerance
                && rect.Top <= screen.Top + tolerance
                && rect.Right >= screen.Right - tolerance
                && rect.Bottom >= screen.Bottom - tolerance;
        }

        /// <summary>
        /// PID of the (root) window under the given point, or 0 when there is none.
        /// Used by the UIPI check to see whether the target belongs to an elevated process.
        /// </summary>
        public uint GetPidAt(NativeMethods.POINT pt)
        {
            IntPtr hWnd = NativeMethods.WindowFromPoint(pt);
            if (hWnd == IntPtr.Zero) return 0;

            IntPtr rootHwnd = NativeMethods.GetAncestor(hWnd, NativeMethods.GA_ROOT);
            if (rootHwnd != IntPtr.Zero) hWnd = rootHwnd;

            NativeMethods.GetWindowThreadProcessId(hWnd, out uint pid);
            return pid;
        }

        private string GetProcessName(uint pid)
        {
            lock (_cacheLock)
            {
                if (_pidCache.TryGetValue(pid, out var entry))
                {
                    // Reduce cache TTL to avoid stale PID reuse issues
                    if ((DateTime.Now - entry.timestamp).TotalSeconds < 2)
                        return entry.name;
                    _pidCache.Remove(pid);
                }
            }

            string name = "";
            IntPtr hProcess = IntPtr.Zero;
            try
            {
                // Use PROCESS_QUERY_LIMITED_INFORMATION: safer, works for elevated/system processes
                hProcess = NativeMethods.OpenProcess(
                    NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION,
                    false, pid);
                if (hProcess != IntPtr.Zero)
                {
                    var sb = new System.Text.StringBuilder(512);
                    uint size = (uint)sb.Capacity;
                    if (NativeMethods.QueryFullProcessImageName(hProcess, 0, sb, ref size))
                    {
                        name = System.IO.Path.GetFileNameWithoutExtension(sb.ToString());
                    }
                }
            }
            catch
            {
                name = "";
            }
            finally
            {
                if (hProcess != IntPtr.Zero)
                    NativeMethods.CloseHandle(hProcess);
            }

            if (string.IsNullOrEmpty(name))
                name = "unknown";

            lock (_cacheLock)
            {
                if (_pidCache.Count > 256)
                {
                    var now = DateTime.Now;
                    foreach (var stale in _pidCache.Where(kv => (now - kv.Value.timestamp).TotalSeconds >= 10).Select(kv => kv.Key).ToList())
                        _pidCache.Remove(stale);
                }
                _pidCache[pid] = (name, DateTime.Now);
            }

            return name;
        }
    }
}
