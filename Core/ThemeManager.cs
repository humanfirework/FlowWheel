using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace FlowWheel.Core
{
    public static class ThemeManager
    {
        #region Native Methods for Window Frame Theme
        private enum DwmWindowAttribute : uint
        {
            DWMWA_USE_IMMERSIVE_DARK_MODE = 20,
            DWMWA_SYSTEMBACKDROP_TYPE = 38,
        }

        /// <summary>Windows 11 system backdrop materials (DWMWA_SYSTEMBACKDROP_TYPE values).</summary>
        public enum BackdropType
        {
            None = 1,
            Mica = 2,
            Acrylic = 3,
            MicaAlt = 4
        }

        // Immersive dark mode: available since Windows 10 1809 (build 17763).
        // Attribute 19 was used by 1809-1909, attribute 20 by 20H1 (build 18985) and later.
        private const int MinBuildForImmersiveDark = 17763;
        private const int ImmersiveDarkAttributeOld = 19;
        private const int ImmersiveDarkAttributeNew = 20;

        // Mica shipped with Windows 11 22H2 (build 22621)
        private const int MinBuildForBackdrop = 22621;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        [StructLayout(LayoutKind.Sequential)]
        private struct RTL_OSVERSIONINFOEX
        {
            internal uint dwOSVersionInfoSize;
            internal uint dwMajorVersion;
            internal uint dwMinorVersion;
            internal uint dwBuildNumber;
            internal uint dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            internal string szCSDVersion;
        }

        [DllImport("ntdll")]
        private static extern int RtlGetVersion(ref RTL_OSVERSIONINFOEX lpVersionInformation);

        private static Version? _osVersion;
        private static Version GetOSVersion()
        {
            if (_osVersion == null)
            {
                RTL_OSVERSIONINFOEX v = new()
                {
                    dwOSVersionInfoSize = (uint)Marshal.SizeOf<RTL_OSVERSIONINFOEX>()
                };
                if (RtlGetVersion(ref v) == 0)
                {
                    _osVersion = new Version((int)v.dwMajorVersion, (int)v.dwMinorVersion, (int)v.dwBuildNumber);
                }
                else
                {
                    _osVersion = Environment.OSVersion.Version;
                }
            }
            return _osVersion;
        }

        /// <summary>
        /// Sets the window frame theme (dark/light) for the title bar
        /// </summary>
        /// <param name="window">The window to apply the theme to</param>
        /// <param name="darkTheme">True for dark theme, false for light theme</param>
        public static bool SetWindowFrameTheme(Window window, bool darkTheme)
        {
            if (window == null) return false;
            var helper = new WindowInteropHelper(window);
            if (helper.Handle == IntPtr.Zero) return false;
            return SetWindowFrameTheme(helper.Handle, darkTheme);
        }

        /// <summary>
        /// Sets the window frame theme (dark/light) for the title bar
        /// </summary>
        /// <param name="hwnd">The window handle</param>
        /// <param name="darkTheme">True for dark theme, false for light theme</param>
        /// <returns>True if successful</returns>
        public static bool SetWindowFrameTheme(IntPtr hwnd, bool darkTheme)
        {
            if (hwnd == IntPtr.Zero) return false;
            int build = GetOSVersion().Build;
            if (build < MinBuildForImmersiveDark) return false;

            int darkMode = darkTheme ? 1 : 0;
            int attribute = build >= 18985 ? ImmersiveDarkAttributeNew : ImmersiveDarkAttributeOld;
            return DwmSetWindowAttribute(hwnd, attribute, ref darkMode, sizeof(int)) == 0;
        }
        #endregion

        /// <summary>
        /// True when the OS-wide app mode (taskbar/apps preference) is dark.
        /// </summary>
        public static bool IsSystemDarkMode()
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                if (key?.GetValue("AppsUseLightTheme") is int light)
                    return light == 0;
            }
            catch { }
            return false;
        }

        /// <summary>
        /// Applies a DWM system backdrop (e.g. Mica) and makes the WPF render surface
        /// transparent so the material shows through. Returns false when the OS or DWM
        /// does not support it — callers must then keep the opaque background.
        /// </summary>
        public static bool TryApplyBackdrop(Window window, BackdropType backdrop)
        {
            if (window == null || GetOSVersion().Build < MinBuildForBackdrop)
                return false;

            var helper = new WindowInteropHelper(window);
            if (helper.Handle == IntPtr.Zero) return false;

            int value = (int)backdrop;
            if (DwmSetWindowAttribute(helper.Handle, (int)DwmWindowAttribute.DWMWA_SYSTEMBACKDROP_TYPE,
                    ref value, sizeof(int)) != 0)
            {
                return false;
            }

            var source = HwndSource.FromHwnd(helper.Handle);
            if (source?.CompositionTarget != null)
            {
                source.CompositionTarget.BackgroundColor = System.Windows.Media.Color.FromArgb(0, 0, 0, 0);
            }
            return true;
        }

        /// <summary>
        /// Removes any system backdrop and restores an opaque render surface.
        /// </summary>
        public static void RemoveBackdrop(Window window)
        {
            if (window == null) return;

            var helper = new WindowInteropHelper(window);
            if (helper.Handle == IntPtr.Zero) return;

            int value = (int)BackdropType.None;
            DwmSetWindowAttribute(helper.Handle, (int)DwmWindowAttribute.DWMWA_SYSTEMBACKDROP_TYPE,
                ref value, sizeof(int));

            var source = HwndSource.FromHwnd(helper.Handle);
            if (source?.CompositionTarget != null)
            {
                // Match the active theme background instead of forcing opaque white in dark mode.
                var bg = window.TryFindResource("Brush.Background") as System.Windows.Media.SolidColorBrush
                    ?? window.Background as System.Windows.Media.SolidColorBrush;
                source.CompositionTarget.BackgroundColor = bg?.Color ?? System.Windows.Media.Colors.White;
            }
        }

        public static void ApplyTheme(bool isDark)
        {
            var appResources = System.Windows.Application.Current.Resources;
            var mergedDictionaries = appResources.MergedDictionaries;

            // Find the existing theme dictionary (if any)
            var themeDictionary = mergedDictionaries.FirstOrDefault(d => 
                d.Source != null && (d.Source.OriginalString.Contains("Themes/Light.xaml") || 
                                     d.Source.OriginalString.Contains("Themes/Dark.xaml")));

            // Use an absolute pack URI bound to the FlowWheel assembly so themes also load
            // when hosted by a test runner or preview process (not just FlowWheel.exe).
            string asmName = typeof(ThemeManager).Assembly.GetName().Name ?? "FlowWheel";
            var newThemeSource = new Uri($"pack://application:,,,/{asmName};component/Themes/{(isDark ? "Dark" : "Light")}.xaml", UriKind.Absolute);
            var newThemeDictionary = new ResourceDictionary { Source = newThemeSource };

            // Replace or add
            if (themeDictionary != null)
            {
                mergedDictionaries.Remove(themeDictionary);
            }
            mergedDictionaries.Add(newThemeDictionary);

            // FluentWindow owns the caption buttons and title text. Keep its light/dark
            // resources in step with FlowWheel's palette, otherwise dark mode leaves
            // dark caption glyphs on the dark Mica surface.
            Wpf.Ui.Appearance.ApplicationThemeManager.Apply(
                isDark ? Wpf.Ui.Appearance.ApplicationTheme.Dark : Wpf.Ui.Appearance.ApplicationTheme.Light,
                Wpf.Ui.Controls.WindowBackdropType.Mica, false);
            
            // Update Config
            if (ConfigManager.Current.IsDarkMode != isDark)
            {
                ConfigManager.Current.IsDarkMode = isDark;
                ConfigManager.Save();
            }
        }

        /// <summary>
        /// Applies theme and sets the window frame theme
        /// </summary>
        /// <param name="isDark">True for dark theme</param>
        /// <param name="window">The window to apply frame theme to</param>
        public static void ApplyTheme(bool isDark, Window? window)
        {
            ApplyTheme(isDark);
            if (window != null)
            {
                SetWindowFrameTheme(window, isDark);
            }
        }
    }
}
