using System;
using System.Collections.Generic;

namespace FlowWheel.Core
{
    /// <summary>Canonical names used by both hotkey capture and the runtime matchers.</summary>
    internal static class KeyTokens
    {
        private static readonly Dictionary<int, string> NamesByVirtualKey = new()
        {
            [0x70] = "F1", [0x71] = "F2", [0x72] = "F3", [0x73] = "F4", [0x74] = "F5", [0x75] = "F6",
            [0x76] = "F7", [0x77] = "F8", [0x78] = "F9", [0x79] = "F10", [0x7A] = "F11", [0x7B] = "F12",
            [0x7C] = "F13", [0x7D] = "F14", [0x7E] = "F15", [0x7F] = "F16", [0x80] = "F17", [0x81] = "F18",
            [0x82] = "F19", [0x83] = "F20", [0x84] = "F21", [0x85] = "F22", [0x86] = "F23", [0x87] = "F24",
            [0x30] = "D0", [0x31] = "D1", [0x32] = "D2", [0x33] = "D3", [0x34] = "D4",
            [0x35] = "D5", [0x36] = "D6", [0x37] = "D7", [0x38] = "D8", [0x39] = "D9",
            [0x41] = "A", [0x42] = "B", [0x43] = "C", [0x44] = "D", [0x45] = "E", [0x46] = "F", [0x47] = "G",
            [0x48] = "H", [0x49] = "I", [0x4A] = "J", [0x4B] = "K", [0x4C] = "L", [0x4D] = "M", [0x4E] = "N",
            [0x4F] = "O", [0x50] = "P", [0x51] = "Q", [0x52] = "R", [0x53] = "S", [0x54] = "T", [0x55] = "U",
            [0x56] = "V", [0x57] = "W", [0x58] = "X", [0x59] = "Y", [0x5A] = "Z",
            [0x20] = "Space", [0x0D] = "Return", [0x09] = "Tab", [0x08] = "Backspace",
            [0x2D] = "Insert", [0x2E] = "Delete", [0x23] = "End", [0x24] = "Home",
            [0x21] = "PageUp", [0x22] = "PageDown", [0x25] = "Left", [0x26] = "Up", [0x27] = "Right", [0x28] = "Down",
            [0x2C] = "PrintScreen", [0x2B] = "Execute", [0x3B] = "Help",
            [0xBF] = "OemQuestion", [0xC0] = "OemTilde", [0xDB] = "OemOpenBrackets", [0xDC] = "OemPipe",
            [0xDD] = "OemCloseBrackets", [0xDE] = "OemQuotes", [0xBC] = "OemComma", [0xBE] = "OemPeriod",
            [0xBD] = "OemMinus", [0xBB] = "OemPlus",
            [0x60] = "NumPad0", [0x61] = "NumPad1", [0x62] = "NumPad2", [0x63] = "NumPad3", [0x64] = "NumPad4",
            [0x65] = "NumPad5", [0x66] = "NumPad6", [0x67] = "NumPad7", [0x68] = "NumPad8", [0x69] = "NumPad9",
            [0x6A] = "NumPadMultiply", [0x6B] = "NumPadAdd", [0x6D] = "NumPadSubtract", [0x6E] = "NumPadDecimal", [0x6F] = "NumPadDivide"
        };

        private static readonly Dictionary<string, int> VirtualKeysByName = BuildReverseLookup();

        private static Dictionary<string, int> BuildReverseLookup()
        {
            var lookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var pair in NamesByVirtualKey) lookup[pair.Value] = pair.Key;
            lookup["Enter"] = 0x0D;
            lookup["Esc"] = 0x1B;
            lookup["Escape"] = 0x1B;
            return lookup;
        }

        public static string? FromVirtualKey(int vkCode) =>
            NamesByVirtualKey.TryGetValue(vkCode, out var name) ? name : null;

        public static bool TryParseVirtualKey(string? token, out int vkCode)
        {
            vkCode = 0;
            if (string.IsNullOrWhiteSpace(token)) return false;
            string value = token.Trim();
            if (VirtualKeysByName.TryGetValue(value, out vkCode)) return true;
            if (value.Length == 1)
            {
                char c = char.ToUpperInvariant(value[0]);
                if (c is >= 'A' and <= 'Z') { vkCode = c; return true; }
                if (c is >= '0' and <= '9') { vkCode = c; return true; }
            }
            if (value.Length >= 2 && (value[0] == 'F' || value[0] == 'f')
                && int.TryParse(value.AsSpan(1), out int functionNumber) && functionNumber is >= 1 and <= 24)
            {
                vkCode = NativeMethods.VK_F1 + functionNumber - 1;
                return true;
            }
            return false;
        }
    }
}
