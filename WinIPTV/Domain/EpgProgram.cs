// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public sealed class EpgProgram : Entity
    {
        public int IptvServiceAccountId { get; set; }
        public required string ChannelId { get; set; }
        public long? StreamId { get; set; }
        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public DateTime ImportedAtUtc { get; set; }
    }
}
