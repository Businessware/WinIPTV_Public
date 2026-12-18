// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text;
namespace WinIPTV.Services
{
    public sealed class AppIcons
    {
        public string AppIcon_24x24 { get; }
        public string AppIcon_44x44 { get; }
        public string LiveTv_24x24 { get; }

        public AppIcons()
        {
            AppIcon_24x24 = Encoding.UTF8.GetString(Properties.Resources.WinIPTV_24x24);
            AppIcon_44x44 = Encoding.UTF8.GetString(Properties.Resources.WinIPTV_44x44);
            LiveTv_24x24 = Encoding.UTF8.GetString(Properties.Resources.LiveTv_24x24);
        }
    }
}
