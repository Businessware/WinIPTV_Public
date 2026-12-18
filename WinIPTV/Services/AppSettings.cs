// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Services
{
    public class AppSettings
    {
        public required XtreamAPI XtreamAPI { get; set; }
        public required VideoSettings Video { get; set; }
        public MetadataSettings Metadata { get; set; } = new();
    }

    public class MetadataSettings
    {
        public TmdbSettings Tmdb { get; set; } = new();
    }

    public class TmdbSettings
    {
        public string ApiBaseUrl { get; set; } = "https://api.themoviedb.org/3";
        public string ImageBaseUrl { get; set; } = "https://image.tmdb.org/t/p";
        public string ProfileImageSize { get; set; } = "w185";
        public string BackdropImageSize { get; set; } = "w1280";
        public string LogoImageSize { get; set; } = "w500";
    }

    public class XtreamAPI
    {
        public required string DefaultProfile { get; set; }
        public int IdleTimeoutSeconds { get; set; } = 60;
        public required Dictionary<string, Profile> Profiles { get; set; } = [];
    }

    public class Profile
    {
        public string? LiveUrlExtension { get; set; }
        public required Dictionary<string, string> UrlFormat { get; set; }
    }

    public class VideoSettings
    {
        public PlaybackRetrySettings PlaybackRetry { get; set; } = new();
    }

    public class PlaybackRetrySettings
    {
        public int MaxRetries { get; set; } = 4;
        public int RetryDelaySeconds { get; set; } = 2;
    }
}
