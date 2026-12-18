// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    /// <summary>
    /// Single EPG event entry from get_simple_data_table / get_simple_date_table.
    /// </summary>
    public sealed class SimpleDataTableEpgEntries
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        /// <summary>Start time as unix timestamp string or other provider-specific format.</summary>
        [JsonPropertyName("start")]
        public string? StartRaw { get; set; }

        /// <summary>End time as unix timestamp string or other provider-specific format.</summary>
        [JsonPropertyName("end")]
        public string? EndRaw { get; set; }

        /// <summary>Whether this program is currently playing, usually "0" or "1".</summary>
        [JsonPropertyName("now_playing")]
        public string? NowPlaying { get; set; }
    }
}
