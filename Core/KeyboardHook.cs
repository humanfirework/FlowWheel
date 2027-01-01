using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace FlowWheel.Core
{
    public class KeyboardHook : BaseHook
    {
        private readonly NativeMethods.LowLevelKeyboardProc _proc;
        // Same reuse as MouseHook: callbacks are serialized on the hook thread and handled
        // synchronously, so typing does not allocate an EventArgs per key event.
        private readonly KeyboardEventArgs _callbackArgs = new();

        public event EventHandler<KeyboardEventArgs>? KeyboardEvent;

        // Keys that are physically held down right now. While a key is held, Windows
        // re-sends WM_KEYDOWN roughly 30 times per second; without this bookkeeping a
        // held trigger key would toggle auto-scroll on and off in a strobe.
        private readonly HashSet<int> _downKeys = new HashSet<int>();
        private readonly object _downKeysLock = new object();

        protected override IntPtr SetHook()
        {
            IntPtr moduleHandle = GetModuleHandle();
            return NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _proc, moduleHandle, 0);
        }

        public KeyboardHook()
        {
            _proc = HookCallback;
            InitializeHook(); // Must be called AFTER _proc is initialized
        }

        /// <summary>
        /// Forgets every held key. Called after the hook is reinstalled, because key-up
        /// events that arrive while the hook was down are lost forever and would
        /// otherwise make the key look permanently pressed.
        /// </summary>
        public void ResetKeyState()
        {
            lock (_downKeysLock)
            {
                _downKeys.Clear();
            }
        }

        public override bool Reinstall()
        {
            bool ok = base.Reinstall();
            ResetKeyState();
            return ok;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    int msg = (int)wParam;
                    NativeMethods.KBDLLHOOKSTRUCT? hookStruct = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);

                    if (hookStruct != null)
                    {
                        int vkCode = (int)hookStruct.Value.vkCode;
                        bool isKeyDown = msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN;
                        bool isKeyUp = msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP;

                        bool isRepeat = false;
                        if (isKeyDown)
                        {
                            lock (_downKeysLock)
                            {
                                isRepeat = !_downKeys.Add(vkCode);
                            }

                            // UAC prompts and the secure desktop swallow key-up messages. If the
                            // physical key is no longer down, the next key-down is a fresh press,
                            // not an auto-repeat — otherwise the trigger key gets ignored forever.
                            if (isRepeat && (NativeMethods.GetAsyncKeyState(vkCode) & 0x8000) == 0)
                            {
                                isRepeat = false;
                            }
                        }
                        else if (isKeyUp)
                        {
                            lock (_downKeysLock) _downKeys.Remove(vkCode);
                        }

                        _callbackArgs.Reset(msg, vkCode, isRepeat);
                        KeyboardEvent?.Invoke(this, _callbackArgs);

                        if (_callbackArgs.Handled)
                        {
                            return (IntPtr)1;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Never let an exception escape into native Win32 hook dispatch: it can
                // terminate the process and cause Windows to silently drop the hook.
                System.Diagnostics.Debug.WriteLine($"KeyboardHook callback error: {ex}");
            }
            return CallNextHook(nCode, wParam, lParam);
        }
    }

    public class KeyboardEventArgs : EventArgs
    {
        public int Message { get; private set; }
        public int VkCode { get; private set; }
        /// <summary>True for the auto-repeat keydowns Windows emits while a key is held.</summary>
        public bool IsRepeat { get; private set; }
        public bool Handled { get; set; }

        public KeyboardEventArgs()
        {
        }

        public KeyboardEventArgs(int msg, int vkCode, bool isRepeat = false)
        {
            Reset(msg, vkCode, isRepeat);
        }

        internal void Reset(int msg, int vkCode, bool isRepeat)
        {
            Message = msg;
            VkCode = vkCode;
            IsRepeat = isRepeat;
            Handled = false;
        }
    }
}
