using System;
using System.Windows;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;
using Wpf.Ui.Markup;

namespace FlowWheel.Core
{
    /// <summary>
    /// WPF-UI ships large theme and control dictionaries. Merging them into
    /// Application.Resources at startup costs tens of MB even for users who only run
    /// the tray app and never open Settings/Update. Keep the startup path lean and merge
    /// them the first time a FluentWindow is about to be created.
    /// </summary>
    public static class UiResources
    {
        public static bool IsLoaded { get; private set; }

        /// <summary>
        /// Ensures WPF-UI's theme + controls dictionaries are present. Must be called on
        /// the UI thread before constructing a FluentWindow (SettingsWindow/UpdateWindow).
        /// </summary>
        public static void EnsureLoaded(bool isDark)
        {
            if (IsLoaded) return;
            var app = System.Windows.Application.Current;
            if (app == null) return;

            try
            {
                var dictionaries = app.Resources.MergedDictionaries;
                var themes = new ThemesDictionary
                {
                    Theme = isDark ? ApplicationTheme.Dark : ApplicationTheme.Light
                };
                var controls = new ControlsDictionary();

                // Preserve the original lookup order: WPF-UI theme -> controls -> FlowWheel
                // language/Generic/theme dictionaries, so FlowWheel's own resources win.
                if (dictionaries.Count == 0)
                {
                    dictionaries.Add(themes);
                    dictionaries.Add(controls);
                }
                else
                {
                    dictionaries.Insert(0, themes);
                    dictionaries.Insert(1, controls);
                }

                IsLoaded = true;
                ApplyTheme(isDark);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UiResources.EnsureLoaded failed: {ex.Message}");
                IsLoaded = false;
            }
        }

        /// <summary>Keeps WPF-UI windows in step with the active theme once loaded.</summary>
        public static void ApplyTheme(bool isDark)
        {
            if (!IsLoaded) return;
            ApplicationThemeManager.Apply(
                isDark ? ApplicationTheme.Dark : ApplicationTheme.Light,
                WindowBackdropType.Mica,
                false);
        }
    }
}