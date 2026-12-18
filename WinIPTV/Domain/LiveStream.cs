// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    public class LiveStream : BaseStream
    {
        [JsonPropertyName("num")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? Num { get; set; }

        [JsonPropertyName("stream_type")]
        [Required]
        public string StreamType { get; set; } = "live";

        // Critical: can be > Int32 and/or emitted as a string
        [JsonPropertyName("stream_id")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long StreamId { get; set; }

        [JsonPropertyName("name")]
        public required string Name { get; set; }

        [JsonPropertyName("stream_icon")]
        public string? StreamIcon { get; set; }

        [JsonPropertyName("epg_channel_id")]
        public string? EpgChannelId { get; set; }

        // Often unix timestamp as number/string; keep as string if you don't compute with it.
        [JsonPropertyName("added")]
        public string? Added { get; set; }

        [JsonPropertyName("is_adult")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? IsAdult { get; set; }

        // Varies (string/number); keep string for max tolerance
        [JsonPropertyName("category_id")]
        public string? CategoryId { get; set; }

        // Critical: can contain large values and/or strings; some providers emit null
        [JsonPropertyName("category_ids")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public List<long> CategoryIds { get; set; } = [];

        [JsonPropertyName("custom_sid")]
        public string? CustomSid { get; set; }

        [JsonPropertyName("tv_archive")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? TvArchive { get; set; }

        [JsonPropertyName("direct_source")]
        public string? DirectSource { get; set; }

        public string? TvgName { get; set; }

        public string? GroupTitle { get; set; }

        public string? Catchup { get; set; }

        public string? CatchupSource { get; set; }

        public string? CatchupDays { get; set; }

        public string? Timeshift { get; set; }

        public string? Radio { get; set; }

        public string? ParentCode { get; set; }

        public string? AudioTrack { get; set; }

        public string? AspectRatio { get; set; }

        public string? RawM3uAttributes { get; set; }

        [JsonPropertyName("tv_archive_duration")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? TvArchiveDuration { get; set; }

        [JsonPropertyName("container_extension")]
        public string? ContainerExtension { get; set; }

        [JsonIgnore]
        public DateTime? LastPlayedAt { get; set; }

        public override string sid => StreamId.ToString();
        public override string sname => Name;
        public override string? stype => ContainerExtension;

        public LiveStream() { }
    }
}
