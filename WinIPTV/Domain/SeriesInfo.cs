// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json;
using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    public class SeriesInfo
    {
        [JsonPropertyName("info")]
        public SeriesInfoDetails? Info { get; set; }

        [JsonPropertyName("seasons")]
        public List<SeasonInfo> Seasons { get; set; } = [];

        [JsonPropertyName("episodes")]
        public Dictionary<string, List<EpisodeStream>> Episodes { get; set; } = [];

        public SeriesInfoDetails Details => Info ?? new SeriesInfoDetails();

        public SeriesInfo() { }
    }

    public sealed class SeriesInfoDetails
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("cover")]
        public string? Cover { get; set; }

        [JsonPropertyName("cover_big")]
        public string? CoverBig { get; set; }

        [JsonPropertyName("plot")]
        public string? Plot { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("genre")]
        public string? Genre { get; set; }

        [JsonPropertyName("release_date")]
        public string? ReleaseDate { get; set; }

        [JsonPropertyName("rating")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? Rating { get; set; }

        [JsonPropertyName("backdrop_path")]
        public JsonElement BackdropPath { get; set; }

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

        public string? Title => FirstNonEmpty(Name, GetString("title"), GetString("o_name"));

        public string? PosterUrl => FirstNonEmpty(Cover, CoverBig, GetString("poster"), GetString("movie_image"));

        public int? TmdbId => GetInt("tmdb_id", "tmdbid", "tmdb");

        public string? PlotText => FirstNonEmpty(Plot, Description);

        public string? BackdropUrl => FirstNonEmpty(
            GetFirstString(BackdropPath),
            GetString("backdrop"),
            GetString("background"),
            GetString("fanart"));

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
                    return GetFirstString(entry.Value);
                }
            }

            return null;
        }

        private int? GetInt(params string[] keys)
        {
            if (ExtensionData is null)
            {
                return null;
            }

            foreach (var key in keys)
            {
                foreach (var entry in ExtensionData)
                {
                    if (!string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var text = GetFirstString(entry.Value);
                    if (int.TryParse(text, out var parsed) && parsed > 0)
                    {
                        return parsed;
                    }
                }
            }

            return null;
        }

        internal static string? GetFirstString(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Number => element.ToString(),
                JsonValueKind.Array => element.EnumerateArray()
                    .Select(GetFirstString)
                    .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)),
                JsonValueKind.Object => element.EnumerateObject()
                    .Select(property => GetFirstString(property.Value))
                    .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)),
                _ => null
            };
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
                    return GetFirstString(property.Value);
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
