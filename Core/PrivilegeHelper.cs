using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace FlowWheel.Core
{
    /// <summary>
    /// Windows integrity-level helpers.
    ///
    /// FlowWheel runs as a standard user by default. Because of UIPI, a standard process
    /// never receives input events for, and can never inject input into, a window that
    /// belongs to an elevated process (Task Manager, an admin Chrome/IDE, installers...).
    /// The result used to be a silent "the app is broken" — now we detect it and offer a
    /// one-click restart with elevation instead.
    /// </summary>
    public static class PrivilegeHelper
    {
        private static readonly object _cacheLock = new object();
        private static readonly Dictionary<uint, (bool elevated, DateTime stamp)> _cache = new();
        private const double CacheSeconds = 10.0;

        private static bool? _selfElevated;

        /// <summary>True when this FlowWheel process was launched elevated.</summary>
        public static bool IsRunningAsAdmin()
        {
            if (_selfElevated.HasValue) return _selfElevated.Value;

            bool elevated;
            try
            {
                using var self = Process.GetCurrentProcess();
                elevated = IsProcessElevatedUncached((uint)self.Id);
            }
            catch
            {
                elevated = false;
            }

            _selfElevated = elevated;
            return elevated;
        }

        /// <summary>True when the process owning the given PID runs at high integrity.</summary>
        public static bool IsProcessElevated(uint pid)
        {
            if (pid == 0) return false;

            lock (_cacheLock)
            {
                if (_cache.TryGetValue(pid, out var entry) &&
                    (DateTime.Now - entry.stamp).TotalSeconds < CacheSeconds)
                {
                    return entry.elevated;
                }
            }

            bool elevated;
            try
            {
                elevated = IsProcessElevatedUncached(pid);
            }
            catch
            {
                elevated = false;
            }

            lock (_cacheLock)
            {
                _cache[pid] = (elevated, DateTime.Now);
                // PIDs are reused and old entries would otherwise accumulate forever.
                if (_cache.Count > 64)
                {
                    var now = DateTime.Now;
                    foreach (var key in new List<uint>(_cache.Keys))
                    {
                        if ((now - _cache[key].stamp).TotalSeconds >= CacheSeconds)
                            _cache.Remove(key);
                    }
                }
            }

            return elevated;
        }

        private static bool IsProcessElevatedUncached(uint pid)
        {
            IntPtr hProcess = IntPtr.Zero;
            IntPtr hToken = IntPtr.Zero;
            IntPtr elevationPtr = IntPtr.Zero;

            try
            {
                hProcess = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (hProcess == IntPtr.Zero) return false;

                if (!NativeMethods.OpenProcessToken(hProcess, NativeMethods.TOKEN_QUERY, out hToken) || hToken == IntPtr.Zero)
                    return false;

                int size = Marshal.SizeOf<NativeMethods.TOKEN_ELEVATION>();
                elevationPtr = Marshal.AllocHGlobal(size);
                if (!NativeMethods.GetTokenInformation(hToken, NativeMethods.TokenElevation, elevationPtr, size, out _))
                    return false;

                var elevation = Marshal.PtrToStructure<NativeMethods.TOKEN_ELEVATION>(elevationPtr);
                return elevation.TokenIsElevated != 0;
            }
            finally
            {
                if (elevationPtr != IntPtr.Zero) Marshal.FreeHGlobal(elevationPtr);
                if (hToken != IntPtr.Zero) NativeMethods.CloseHandle(hToken);
                if (hProcess != IntPtr.Zero) NativeMethods.CloseHandle(hProcess);
            }
        }

        /// <summary>
        /// Relaunches FlowWheel with an elevation prompt. Returns false when the user
        /// cancels the UAC prompt or the restart could not be started.
        /// </summary>
        public static bool TryRestartAsAdmin()
        {
            try
            {
                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exePath)) return false;

                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    // The new elevated instance waits briefly for our single-instance mutex;
                    // otherwise it may see the old process still holding it and exit silently.
                    Arguments = "--elevated-restart",
                    Verb = "runas",
                    UseShellExecute = true,
                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory
                });

                return true;
            }
            catch
            {
                // Almost always the user dismissing the UAC prompt.
                return false;
            }
        }
    }
}
