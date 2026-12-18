// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    public class SeasonInfo
    {
        [JsonPropertyName("episode_count")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public required string EpisodeCount { get; set; }

        [JsonPropertyName("season_number")]
        public int SeasonNumber { get; set; }

        public SeasonInfo() { }
    }
}
