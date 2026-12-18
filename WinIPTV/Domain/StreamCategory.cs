// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json.Serialization;

namespace WinIPTV.Domain
{
    public abstract class StreamCategory : Entity
    {
        [JsonIgnore]
        public int IptvServiceAccountId { get; set; }

        // Some providers return this as a number, others as a string.
        // Keep as string for maximum tolerance (as you already do).
        [JsonPropertyName("category_id")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public required string CategoryId { get; set; }

        [JsonPropertyName("category_name")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public required string CategoryName { get; set; }

        // FIX: allow "0"/0/null and avoid Int32 failures
        [JsonPropertyName("parent_id")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long? ParentId { get; set; }

        [JsonIgnore]
        public int StreamCount { get; set; }

        protected StreamCategory() { }

        public enum DefaultCategory
        {
            All,
            Favorites,
            History
        }

        public virtual bool IsAll => CategoryId == DefaultCategory.All.ToString();
        public virtual bool IsFavorites => CategoryId == DefaultCategory.Favorites.ToString();
        public virtual bool IsHistory => CategoryId == DefaultCategory.History.ToString();
    }
}
