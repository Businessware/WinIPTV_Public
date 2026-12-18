// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public class LiveCategory : StreamCategory
    {
        public static LiveCategory All =>
            new()
            {
                CategoryId = DefaultCategory.All.ToString(),
                CategoryName = DefaultCategory.All.ToString()
            };
        public static LiveCategory Favorites =>
            new()
            {
                CategoryId = DefaultCategory.Favorites.ToString(),
                CategoryName = DefaultCategory.Favorites.ToString()
            };
        public static LiveCategory History =>
            new()
            {
                CategoryId = DefaultCategory.History.ToString(),
                CategoryName = DefaultCategory.History.ToString()
            };

        public LiveCategory() { }
    }
}
