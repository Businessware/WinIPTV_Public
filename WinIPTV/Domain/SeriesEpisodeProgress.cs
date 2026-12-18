// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public sealed class SeriesEpisodeProgress : Entity
    {
        public int IptvServiceAccountId { get; set; }

        public int SeriesItemId { get; set; }

        public int SeriesId { get; set; }

        public int SeasonNumber { get; set; }

        public int EpisodeNumber { get; set; }

        public string EpisodeId { get; set; } = string.Empty;

        public string EpisodeTitle { get; set; } = string.Empty;

        public bool IsViewed { get; set; }

        public double ResumePositionSeconds { get; set; }

        public double? DurationSeconds { get; set; }

        public DateTime? LastWatchedAtUtc { get; set; }
    }
}
