// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Extensions
{
    public static class RectangleExtensions
    {
        public static bool IsSameSize(this Rectangle r1, Rectangle r2) =>
            r1.Width == r2.Width && r1.Height == r2.Height;
    }
}
