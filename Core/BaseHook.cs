using System.Diagnostics;

namespace FlowWheel.Core
{
    /// <summary>
    /// Base class for Windows low-level hooks, eliminating code duplication between MouseHook and KeyboardHook.
    /// </summary>
    public abstract class BaseHook : IDisposable
    {
        private IntPtr _hookId = IntPtr.Zero;
        private bool _disposed = false;
        private int _ownerThreadId;
        public int OwnerThreadId => Volatile.Read(ref _ownerThreadId);
        private readonly object _hookStateLock = new object();
        private static IntPtr _cachedModuleHandle = IntPtr.Zero;
        private static readonly object _moduleLock = new object();

        protected BaseHook()
        {
            // Do NOT call SetHook() here - derived class fields are not yet initialized.
            // Derived classes must call InitializeHook() at the end of their constructor.
        }

        /// <summary>
        /// Called by derived classes at the end of their constructor to install the hook.
        /// This ensures delegate fields are initialized before the hook is set.
        /// </summary>
        protected void InitializeHook()
        {
            lock (_hookStateLock)
            {
                Volatile.Write(ref _ownerThreadId, Environment.CurrentManagedThreadId);
                _hookId = SetHook();
            }
            if (_hookId == IntPtr.Zero)
            {
                Debug.WriteLine($"Failed to install {GetType().Name}");
            }
        }

        /// <summary>True while the low-level hook is currently installed.</summary>
        public bool IsHookInstalled
        {
            get { lock (_hookStateLock) return _hookId != IntPtr.Zero; }
        }

        /// <summary>
        /// Re-installs the hook after removing the previous one. Windows silently drops
        /// low-level hooks (callback timeout, sleep/resume, session switch), and it can
        /// also fail outright at startup when the machine is busy. Callers use this to
        /// bring a dead hook back instead of leaving the app permanently broken.
        /// </summary>
        public virtual bool Reinstall()
        {
            lock (_hookStateLock)
            {
                if (_disposed) return false;
                Volatile.Write(ref _ownerThreadId, Environment.CurrentManagedThreadId);
                if (_hookId != IntPtr.Zero)
                {
                    NativeMethods.UnhookWindowsHookEx(_hookId);
                    _hookId = IntPtr.Zero;
                }
                _hookId = SetHook();
                return _hookId != IntPtr.Zero;
            }
        }

        /// <summary>
        /// Subclasses implement this to call SetWindowsHookEx with their specific delegate type.
        /// </summary>
        protected abstract IntPtr SetHook();

        protected IntPtr CallNextHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        /// <summary>
        /// Helper to get the module handle for the current process, used by subclass SetHook implementations.
        /// </summary>
        protected static IntPtr GetModuleHandle()
        {
            if (_cachedModuleHandle != IntPtr.Zero)
                return _cachedModuleHandle;

            lock (_moduleLock)
            {
                if (_cachedModuleHandle != IntPtr.Zero)
                    return _cachedModuleHandle;

                using Process curProcess = Process.GetCurrentProcess();
                using ProcessModule? curModule = curProcess.MainModule;
                
                IntPtr moduleHandle = IntPtr.Zero;
                if (curModule != null)
                {
                    moduleHandle = NativeMethods.GetModuleHandle(curModule.ModuleName);
                }
                
                if (moduleHandle == IntPtr.Zero)
                {
                    moduleHandle = NativeMethods.GetModuleHandle(null);
                }

                _cachedModuleHandle = moduleHandle;
                return moduleHandle;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                lock (_hookStateLock)
                {
                    if (_hookId != IntPtr.Zero)
                    {
                        NativeMethods.UnhookWindowsHookEx(_hookId);
                        _hookId = IntPtr.Zero;
                    }
                }
                _disposed = true;
            }
        }

        ~BaseHook()
        {
            Dispose(false);
        }
    }
}
