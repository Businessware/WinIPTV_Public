// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations.Schema;

namespace WinIPTV.Domain
{
    public class SeriesItem : Entity
    {
        [JsonIgnore]
        public int IptvServiceAccountId { get; set; }

        [JsonPropertyName("series_id")]
        public int SeriesId { get; set; }

        [JsonPropertyName("category_id")]
        public required string CategoryId { get; set; }

        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [JsonPropertyName("year")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ReleaseYear { get; set; }

        [NotMapped]
        [JsonPropertyName("releaseDate")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ReleaseDate { get; set; }

        [NotMapped]
        [JsonPropertyName("release_date")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ReleaseDateAlt { get; set; }

        [JsonPropertyName("cover")]
        public string? Cover { get; set; }

        [JsonIgnore]
        public bool IsFavorite { get; set; }

        [JsonIgnore]
        public bool IsViewed { get; set; }

        public SeriesItem() { }
    }
}
