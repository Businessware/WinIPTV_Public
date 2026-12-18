// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public class SeriesCategory : StreamCategory
    {
        public static SeriesCategory AllSeries =>
            new()
            {
                CategoryId = DefaultSeriesCategory.All.ToString(),
                CategoryName = "All Series"
            };

        public enum DefaultSeriesCategory
        {
            All,
            Favorites,
            ContinueWatching
        }

        public override bool IsAll => CategoryId == DefaultSeriesCategory.All.ToString();
        public override bool IsFavorites => CategoryId == DefaultSeriesCategory.Favorites.ToString();
        public bool IsContinueWatching => CategoryId == DefaultSeriesCategory.ContinueWatching.ToString();

        public SeriesCategory() { }
    }
}
