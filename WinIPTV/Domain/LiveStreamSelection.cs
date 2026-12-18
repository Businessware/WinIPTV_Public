// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt
using WinIPTV.Observables;

namespace WinIPTV.Domain
{
    public class LiveStreamSelection : ObservableObject
    {
        private LiveStream? stream;
        private string? streamFilter;

        public LiveStream? Stream
        {
            get => stream;
            set => SetProperty(ref stream, value);
        }

        public string? StreamFilter
        {
            get => streamFilter;
            set => SetProperty(ref streamFilter, value);
        }

        public void Reset()
        {
            Stream = null;
            StreamFilter = null;
        }
    }
}
