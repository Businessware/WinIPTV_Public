// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public enum AppAppearanceMode
    {
        System = 0,
        Light = 1,
        Dark = 2
    }

    public class AppUserPreferences : Entity, IEquatable<AppUserPreferences>
    {
        public const int DefaultImageCacheMaxSizeMb = 500;

        public bool DarkTheme { get; set; } = true;
        public AppAppearanceMode AppearanceMode { get; set; } = AppAppearanceMode.System;
        public string ThemeName { get; set; } = "Default";
        public DateTime? LastLiveRefresh { get; set; }
        public DateTime? LastVodRefresh { get; set; }
        public DateTime? LastSeriesRefresh { get; set; }
        public int EpgOffsetMinutes { get; set; } = -60;
        public int? MainWindowLeft { get; set; }
        public int? MainWindowTop { get; set; }
        public int? MainWindowWidth { get; set; }
        public int? MainWindowHeight { get; set; }
        public bool MainWindowMaximized { get; set; }
        public string? TmdbApiKey { get; set; }
        public int ImageCacheMaxSizeMb { get; set; } = DefaultImageCacheMaxSizeMb;

        public AppUserPreferences() { }

        public bool Equals(AppUserPreferences? other)
        {
            if (other == null)
            {
                return false;
            }
            if (ReferenceEquals(this, other))
            {
                return true;
            }
            return
                DarkTheme == other.DarkTheme
                &&
                AppearanceMode == other.AppearanceMode
                &&
                ThemeName == other.ThemeName
                &&
                LastLiveRefresh == other.LastLiveRefresh
                &&
                LastVodRefresh == other.LastVodRefresh
                &&
                LastSeriesRefresh == other.LastSeriesRefresh
                &&
                EpgOffsetMinutes == other.EpgOffsetMinutes
                &&
                MainWindowLeft == other.MainWindowLeft
                &&
                MainWindowTop == other.MainWindowTop
                &&
                MainWindowWidth == other.MainWindowWidth
                &&
                MainWindowHeight == other.MainWindowHeight
                &&
                MainWindowMaximized == other.MainWindowMaximized
                &&
                TmdbApiKey == other.TmdbApiKey
                &&
                ImageCacheMaxSizeMb == other.ImageCacheMaxSizeMb;
        }

        public override bool Equals(object? obj) => Equals(obj as AppUserPreferences);

        public override int GetHashCode()
        {
            var hashCode = new HashCode();
            hashCode.Add(DarkTheme);
            hashCode.Add(AppearanceMode);
            hashCode.Add(ThemeName);
            hashCode.Add(LastLiveRefresh);
            hashCode.Add(LastVodRefresh);
            hashCode.Add(LastSeriesRefresh);
            hashCode.Add(EpgOffsetMinutes);
            hashCode.Add(MainWindowLeft);
            hashCode.Add(MainWindowTop);
            hashCode.Add(MainWindowWidth);
            hashCode.Add(MainWindowHeight);
            hashCode.Add(MainWindowMaximized);
            hashCode.Add(TmdbApiKey);
            hashCode.Add(ImageCacheMaxSizeMb);
            return hashCode.ToHashCode();
        }

        public static bool operator ==(AppUserPreferences? left, AppUserPreferences? right) => Equals(left, right);

        public static bool operator !=(AppUserPreferences? left, AppUserPreferences? right) => !Equals(left, right);

        public void Reset()
        {
            DarkTheme = true;
            AppearanceMode = AppAppearanceMode.System;
            ThemeName = "Default";
            EpgOffsetMinutes = -60;
            MainWindowLeft = MainWindowTop = MainWindowWidth = MainWindowHeight = null;
            MainWindowMaximized = false;
            LastLiveRefresh = LastVodRefresh = LastSeriesRefresh = null;
            TmdbApiKey = null;
            ImageCacheMaxSizeMb = DefaultImageCacheMaxSizeMb;
        }
    }
}
