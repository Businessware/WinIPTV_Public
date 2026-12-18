// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Runtime.InteropServices;

namespace WinIPTV
{
    [ComVisible(true)]
    public class WinFormInterop(MainForm mainForm)
    {
        private readonly MainForm _mainForm = mainForm;

        public void ToggleFullScreenFromJs()
        {
            _mainForm.ToggleFullScreen();
            NotifyBlazor();
        }

        public void ExitFullScreenFromJs()
        {
            if (_mainForm.IsFullScreen)
            {
                _mainForm.ToggleFullScreen();
                NotifyBlazor();
            }
        }

        public bool IsFullScreen() => _mainForm.IsFullScreen;

        private void NotifyBlazor() =>
            _mainForm.BlazorWebView.WebView.ExecuteScriptAsync(
                $"onFullScreenChanged({_mainForm.IsFullScreen.ToString().ToLower()});");
    }
}
