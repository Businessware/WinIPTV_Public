// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    public class VodStream : BaseStream
    {
        [JsonPropertyName("stream_id")]
        public int StreamId { get; set; }

        [JsonPropertyName("category_id")]
        public required string CategoryId { get; set; }

        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [JsonPropertyName("stream_icon")]
        public string? StreamIcon { get; set; }

        [JsonPropertyName("year")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ReleaseYear { get; set; }

        [JsonPropertyName("container_extension")]
        public required string ContainerExtension { get; set; }

        [JsonIgnore]
        public bool IsViewed { get; set; }

        [JsonIgnore]
        public double ResumePositionSeconds { get; set; }

        [JsonIgnore]
        public double? DurationSeconds { get; set; }

        [JsonIgnore]
        public DateTime? LastWatchedAtUtc { get; set; }

        public override string sid => StreamId.ToString();

        public override string sname => Name;

        public override string? stype => ContainerExtension;

        public VodStream() { }
    }
}
