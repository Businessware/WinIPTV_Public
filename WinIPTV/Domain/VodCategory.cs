// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public class VodCategory : StreamCategory
    {
        public static VodCategory AllMovies =>
            new()
            {
                CategoryId = DefaultVodCategory.All.ToString(),
                CategoryName = "All Movies"
            };

        public enum DefaultVodCategory
        {
            All,
            Favorites,
            ContinueWatching
        }

        public override bool IsAll => CategoryId == DefaultVodCategory.All.ToString();
        public override bool IsFavorites => CategoryId == DefaultVodCategory.Favorites.ToString();
        public bool IsContinueWatching => CategoryId == DefaultVodCategory.ContinueWatching.ToString();

        public VodCategory() { }
    }
}
