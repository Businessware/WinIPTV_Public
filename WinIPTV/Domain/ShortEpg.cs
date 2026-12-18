// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    /// <summary>
    /// Top-level response for get_short_epg.
    /// </summary>
    public sealed class ShortEpgEntries
    {
        [JsonPropertyName("epg_listings")]
        public List<ShortEpg>? Listings { get; set; }
    }

    /// <summary>
    /// Single EPG event from get_short_epg.
    /// </summary>
    public sealed class ShortEpg
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        /// <summary>Start time as unix timestamp string.</summary>
        [JsonPropertyName("start")]
        public string? StartRaw { get; set; }

        /// <summary>End time as unix timestamp string.</summary>
        [JsonPropertyName("end")]
        public string? EndRaw { get; set; }

        [JsonPropertyName("start_timestamp")]
        public string? StartTimestampRaw { get; set; }

        [JsonPropertyName("stop_timestamp")]
        public string? StopTimestampRaw { get; set; }
    }
}
