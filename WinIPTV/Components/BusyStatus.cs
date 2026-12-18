// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.AspNetCore.Components;

namespace WinIPTV.Components
{
    public sealed class BusyStatus
    {
        public const string Transparent = "#00000000";
        public bool IsBusy { get; }
        public string? Message { get; }
        public MudBlazor.Color Color { get; } = MudBlazor.Color.Primary;
        public string? BackColor { get; set; } = Transparent;
        public bool ShowAnnotations { get; set; } = true;
        public ComponentBase? Component { get; set; }

        public static BusyStatus Reset(ComponentBase? component) => new(false, component, null, false);
        public static BusyStatus NoShowBusy(ComponentBase component) => new(true, component, null, false);
        public static BusyStatus ShowBusy(ComponentBase component) => new(true, component);

        public BusyStatus(
            bool isBusy,
            ComponentBase? component,
            string? message = null,
            bool showAnnotations = true,
            MudBlazor.Color color = MudBlazor.Color.Primary,
            string? backColor = Transparent)
        {
            Component = component;
            IsBusy = isBusy;
            Message = message;
            ShowAnnotations = showAnnotations;
            Color = color;
            BackColor = backColor;
        }

        public bool IsComponentBusy(ComponentBase component)
        {
            return !(Component == null || Component != component);
        }

        public static string OpacityPercent(int percent)
        {
            if (percent is < 0 or > 255)
            {
                return Transparent;
            }
            return $"#000000{(int)((double)percent * 255 / 100):X2}";
        }
    }
}
