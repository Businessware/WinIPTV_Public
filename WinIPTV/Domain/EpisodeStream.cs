// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json;
using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    public class EpisodeStream : BaseStream
    {
        [JsonPropertyName("id")]
        public required string EpisodeId { get; set; }

        [JsonPropertyName("episode_num")]
        public int EpisodeNum { get; set; }

        [JsonPropertyName("title")]
        public required string Title { get; set; }

        [JsonPropertyName("container_extension")]
        public required string ContainerExtension { get; set; }

        [JsonPropertyName("info")]
        public EpisodeInfoDetails? Info { get; set; }

        public override string sid => EpisodeId;

        public override string sname => Title;

        public override string? stype => ContainerExtension;

        public EpisodeStream() { }
    }

    public sealed class EpisodeInfoDetails
    {
        [JsonPropertyName("movie_image")]
        public string? MovieImage { get; set; }

        [JsonPropertyName("cover")]
        public string? Cover { get; set; }

        [JsonPropertyName("cover_big")]
        public string? CoverBig { get; set; }

        [JsonPropertyName("plot")]
        public string? Plot { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("duration")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? Duration { get; set; }

        [JsonPropertyName("duration_secs")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? DurationSeconds { get; set; }

        [JsonPropertyName("release_date")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ReleaseDate { get; set; }

        [JsonPropertyName("releasedate")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? ReleaseDateAlt { get; set; }

        [JsonPropertyName("cast")]
        public JsonElement Cast { get; set; }

        [JsonPropertyName("crew")]
        public JsonElement Crew { get; set; }

        [JsonPropertyName("director")]
        public string? Director { get; set; }

        [JsonPropertyName("actors")]
        public string? Actors { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtensionData { get; set; }

        public string? PosterUrl => FirstNonEmpty(MovieImage, Cover, CoverBig, GetString("still_path"), GetString("poster"));

        public string? AirDate => FirstNonEmpty(ReleaseDate, ReleaseDateAlt, GetString("air_date"), GetString("aired"));

        public IReadOnlyList<VodCredit> Credits
        {
            get
            {
                var credits = new List<VodCredit>();
                AddCredits(credits, Cast, defaultRole: null);
                AddCredits(credits, Crew, defaultRole: null);
                AddNameCredits(credits, Actors, defaultRole: null);
                AddNameCredits(credits, Director, defaultRole: "Director");

                return credits
                    .Where(credit => !string.IsNullOrWhiteSpace(credit.Name))
                    .GroupBy(credit => credit.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(group => group.First())
                    .Take(24)
                    .ToList();
            }
        }

        private string? GetString(string key)
        {
            if (ExtensionData is null)
            {
                return null;
            }

            foreach (var entry in ExtensionData)
            {
                if (string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    return SeriesInfoDetails.GetFirstString(entry.Value);
                }
            }

            return null;
        }

        private static void AddCredits(List<VodCredit> credits, JsonElement element, string? defaultRole)
        {
            if (element.ValueKind == JsonValueKind.Undefined
                || element.ValueKind == JsonValueKind.Null)
            {
                return;
            }

            if (element.ValueKind == JsonValueKind.String)
            {
                AddNameCredits(credits, element.GetString(), defaultRole);
                return;
            }

            if (element.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var entry in element.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.String)
                {
                    AddNameCredits(credits, entry.GetString(), defaultRole);
                    continue;
                }

                if (entry.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var name = FirstNonEmpty(
                    GetPropertyString(entry, "name"),
                    GetPropertyString(entry, "actor"),
                    GetPropertyString(entry, "person"));
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                credits.Add(
                    new VodCredit(
                        name,
                        FirstNonEmpty(GetPropertyString(entry, "character"), GetPropertyString(entry, "role"), defaultRole),
                        FirstNonEmpty(
                            GetPropertyString(entry, "profile_path"),
                            GetPropertyString(entry, "profile"),
                            GetPropertyString(entry, "image"),
                            GetPropertyString(entry, "photo"),
                            GetPropertyString(entry, "portrait"),
                            GetPropertyString(entry, "avatar"),
                            GetPropertyString(entry, "thumb"),
                            GetPropertyString(entry, "thumbnail"))));
            }
        }

        private static void AddNameCredits(List<VodCredit> credits, string? value, string? defaultRole)
        {
            foreach (var name in SplitNames(value))
            {
                credits.Add(new VodCredit(name, defaultRole, null));
            }
        }

        private static string? GetPropertyString(JsonElement element, string name)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return SeriesInfoDetails.GetFirstString(property.Value);
                }
            }

            return null;
        }

        private static List<string> SplitNames(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return [];
            }

            return value
                .Split([',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToList();
        }

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();
    }
}
