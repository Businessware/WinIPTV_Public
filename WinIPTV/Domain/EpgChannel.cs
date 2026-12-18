// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public sealed class EpgChannel : Entity
    {
        public int IptvServiceAccountId { get; set; }
        public required string ChannelId { get; set; }
        public string? DisplayName { get; set; }
        public DateTime ImportedAtUtc { get; set; }
    }
}
