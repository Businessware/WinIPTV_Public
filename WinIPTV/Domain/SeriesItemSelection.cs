// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Observables;

namespace WinIPTV.Domain
{
    public class SeriesItemSelection : ObservableObject
    {
        private SeriesItem? series;
        private string? seriesFilter;

        public SeriesItem? Series
        {
            get => series;
            set => SetProperty(ref series, value);
        }

        public string? SeriesFilter
        {
            get => seriesFilter;
            set => SetProperty(ref seriesFilter, value);
        }

        public void Reset()
        {
            Series = null;
            SeriesFilter = null;
        }
    }
}
