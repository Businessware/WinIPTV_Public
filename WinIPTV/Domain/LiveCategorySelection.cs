// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Observables;

namespace WinIPTV.Domain
{
    public class LiveCategorySelection : ObservableObject
    {
        private LiveCategory? category;
        private string? categoryFilter;

        public LiveCategory? Category
        {
            get => category;
            set => SetProperty(ref category, value);
        }

        public string? CategoryFilter
        {
            get => categoryFilter;
            set => SetProperty(ref categoryFilter, value);
        }

        public void Reset()
        {
            Category = null;
            CategoryFilter = null;
        }
    }
}
