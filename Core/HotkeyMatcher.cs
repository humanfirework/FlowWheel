using System;
using System.Collections.Generic;

namespace FlowWheel.Core
{
    internal class HotkeyMatcher
    {
        private string _lastParsedHotkey = "";
        private bool _needsCtrl = false;
        private bool _needsShift = false;
        private bool _needsAlt = false;
        private bool _needsWin = false;
        private int _vkCode = 0;
        private string _mouseButton = "";

        private static readonly HashSet<string> _modifierKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "Ctrl", "Control", "Alt", "Shift", "Win", "Windows", "LWin", "RWin"
        };

        private static readonly HashSet<string> _mouseKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "MiddleMouse", "Middle", "XButton1", "XButton2"
        };

        public static string NormalizeKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return "";
            var parts = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in key.Split('+'))
            {
                var part = p.Trim();
                if (string.IsNullOrEmpty(part)) continue;
                // Compare using the same canonical tokens the runtime parser accepts;
                // otherwise "Control+Alt+S" and "Ctrl+Alt+S" would evade conflict checks.
                if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || part.Equals("Control", StringComparison.OrdinalIgnoreCase)) part = "Ctrl";
                else if (part.Equals("Win", StringComparison.OrdinalIgnoreCase) || part.Equals("Windows", StringComparison.OrdinalIgnoreCase)) part = "Win";
                else if (KeyTokens.TryParseVirtualKey(part, out int virtualKey)) part = KeyTokens.FromVirtualKey(virtualKey) ?? part;
                parts.Add(part);
            }
            return string.Join("+", parts);
        }

        public static bool AreKeysEqual(string key1, string key2)
        {
            if (string.IsNullOrWhiteSpace(key1) && string.IsNullOrWhiteSpace(key2)) return true;
            if (string.IsNullOrWhiteSpace(key1) || string.IsNullOrWhiteSpace(key2)) return false;
            return string.Equals(NormalizeKey(key1), NormalizeKey(key2), StringComparison.OrdinalIgnoreCase);
        }

        public bool IsMatch(int vkCode, string hotkey)
        {
            if (string.IsNullOrEmpty(hotkey)) return false;

            ParseIfChanged(hotkey);

            if (!ModifiersMatch()) return false;
            if (_vkCode > 0 && vkCode == _vkCode) return true;
            return false;
        }

        /// <summary>Matches mouse-button global hotkeys captured by the settings page.</summary>
        public bool IsMouseButtonMatch(int message, int mouseData, string hotkey)
        {
            if (string.IsNullOrEmpty(hotkey)) return false;
            ParseIfChanged(hotkey);
            if (_mouseButton.Length == 0 || !ModifiersMatch()) return false;
            string pressed = message switch
            {
                NativeMethods.WM_MBUTTONDOWN => "MiddleMouse",
                NativeMethods.WM_XBUTTONDOWN when mouseData == 1 => "XButton1",
                NativeMethods.WM_XBUTTONDOWN when mouseData == 2 => "XButton2",
                _ => ""
            };
            return pressed == _mouseButton;
        }

        private bool ModifiersMatch() =>
            _needsCtrl == NativeMethods.IsCtrlPressed()
            && _needsAlt == NativeMethods.IsAltPressed()
            && _needsShift == NativeMethods.IsShiftPressed()
            && _needsWin == NativeMethods.IsWinPressed();

        private void ParseIfChanged(string hotkey)
        {
            if (hotkey == _lastParsedHotkey) return;
            _lastParsedHotkey = hotkey;

            _needsCtrl = false;
            _needsShift = false;
            _needsAlt = false;
            _needsWin = false;
            _vkCode = 0;
            _mouseButton = "";

            string[] parts = hotkey.Split('+');
            foreach (var part in parts)
            {
                var p = part.Trim();
                if (p.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || p.Equals("Control", StringComparison.OrdinalIgnoreCase)) _needsCtrl = true;
                else if (p.Equals("Alt", StringComparison.OrdinalIgnoreCase)) _needsAlt = true;
                else if (p.Equals("Shift", StringComparison.OrdinalIgnoreCase)) _needsShift = true;
                else if (p.Equals("Win", StringComparison.OrdinalIgnoreCase) || p.Equals("Windows", StringComparison.OrdinalIgnoreCase)) _needsWin = true;
                else if (KeyTokens.TryParseVirtualKey(p, out int keyCode)) _vkCode = keyCode;
                else if (p.Equals("MiddleMouse", StringComparison.OrdinalIgnoreCase) || p.Equals("Middle", StringComparison.OrdinalIgnoreCase)) _mouseButton = "MiddleMouse";
                else if (p.Equals("XButton1", StringComparison.OrdinalIgnoreCase)) _mouseButton = "XButton1";
                else if (p.Equals("XButton2", StringComparison.OrdinalIgnoreCase)) _mouseButton = "XButton2";
            }
        }
    }
}
