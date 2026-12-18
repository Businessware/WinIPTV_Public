// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using MudBlazor;
using MudBlazor.Utilities;

namespace WinIPTV.Services
{
    public class MudBlazorService
    {
        private readonly ThemeService _themeService;

        public MudBlazorService(ThemeService themeService)
        {
            _themeService = themeService;
        }

        public MudColor GetMudColorFromEnum(MudBlazor.Color color)
        {
            Palette palette = _themeService.IsDarkMode
                ? _themeService.CurrentTheme.PaletteDark
                : _themeService.CurrentTheme.PaletteLight;

            return color switch
            {
                MudBlazor.Color.Primary => palette.Primary,
                MudBlazor.Color.Secondary => palette.Secondary,
                MudBlazor.Color.Tertiary => palette.Tertiary,
                MudBlazor.Color.Info => palette.Info,
                MudBlazor.Color.Success => palette.Success,
                MudBlazor.Color.Warning => palette.Warning,
                MudBlazor.Color.Error => palette.Error,
                MudBlazor.Color.Dark => palette.Dark,
                MudBlazor.Color.Surface => palette.Surface,
                MudBlazor.Color.Inherit => palette.Primary, // fallback
                MudBlazor.Color.Default => palette.Surface,
                MudBlazor.Color.Transparent => new MudColor(0, 0, 0, 0),
                _ => new MudColor("#FFFFFF") // default/fallback
            };
        }
    }
}
