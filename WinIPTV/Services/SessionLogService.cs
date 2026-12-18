// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Services
{
    public sealed class SessionLogService
    {
        public string? SessionLogFilePath { get; private set; }

        public void SetSessionLogFilePath(string? path)
            => SessionLogFilePath = path;
    }
}
