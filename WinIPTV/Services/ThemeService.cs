// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.Win32;
using MudBlazor;
using WinIPTV.Domain;
using WinIPTV.Themes;

namespace WinIPTV.Services
{
    public class ThemeService
    {
        private const string PersonalizeSubKey =
            @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const string AppsUseLightThemeValue = "AppsUseLightTheme";

        public event Action? OnThemeChanged;

        public string CurrentThemeName { get; private set; } = "Default";
        public MudTheme CurrentTheme { get; private set; } = AppThemes.DefaultTheme;
        public bool IsDarkMode { get; private set; } = false;
        public AppAppearanceMode AppearanceMode { get; private set; } = AppAppearanceMode.System;

        public ThemeService() { }

        public void SetTheme(string themeName, bool isDarkMode)
        {
            ApplyTheme(
                themeName,
                isDarkMode ? AppAppearanceMode.Dark : AppAppearanceMode.Light,
                isDarkMode);
        }

        public void SetThemeFromPreferences(
            string themeName,
            AppAppearanceMode appearanceMode,
            bool darkThemeFallback)
        {
            ApplyTheme(themeName, appearanceMode, darkThemeFallback);
        }

        public void SetTheme(string themeName, AppAppearanceMode appearanceMode)
        {
            ApplyTheme(themeName, appearanceMode, IsDarkMode);
        }

        public void SetAppearanceMode(AppAppearanceMode appearanceMode)
        {
            ApplyTheme(CurrentThemeName, appearanceMode, IsDarkMode);
        }

        public void RefreshWindowsTheme()
        {
            if (AppearanceMode == AppAppearanceMode.System)
            {
                ApplyTheme(CurrentThemeName, AppearanceMode, IsDarkMode);
            }
        }

        private void ApplyTheme(
            string themeName,
            AppAppearanceMode appearanceMode,
            bool darkThemeFallback)
        {
            var isDarkMode = ResolveDarkMode(appearanceMode, darkThemeFallback);
            if (CurrentThemeName == themeName
                && AppearanceMode == appearanceMode
                && IsDarkMode == isDarkMode)
            {
                return;
            }
            CurrentTheme = AppThemes.GetTheme(themeName);
            CurrentThemeName = themeName;
            AppearanceMode = appearanceMode;
            IsDarkMode = isDarkMode;
            NotifyThemeChanged();
        }

        public void ToggleDarkMode()
        {
            SetTheme(CurrentThemeName, !IsDarkMode);
        }

        public void SetDarkMode(bool value)
        {
            SetTheme(CurrentThemeName, value);
        }

        public static IDictionary<string, MudTheme> Themes => AppThemes.Themes;

        private static bool ResolveDarkMode(AppAppearanceMode appearanceMode, bool darkThemeFallback) =>
            appearanceMode switch
            {
                AppAppearanceMode.System => GetWindowsAppIsDarkMode(darkThemeFallback),
                AppAppearanceMode.Dark => true,
                AppAppearanceMode.Light => false,
                _ => darkThemeFallback
            };

        private static bool GetWindowsAppIsDarkMode(bool fallback)
        {
            using var personalizeKey = Registry.CurrentUser.OpenSubKey(PersonalizeSubKey);
            var value = personalizeKey?.GetValue(AppsUseLightThemeValue);
            return value switch
            {
                int intValue => intValue == 0,
                string stringValue when int.TryParse(stringValue, out var intValue) => intValue == 0,
                _ => fallback
            };
        }

        private void NotifyThemeChanged() => OnThemeChanged?.Invoke();
    }
}
