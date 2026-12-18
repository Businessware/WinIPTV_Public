// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public static class UnixTypes
    {
        public static DateTime? FromUnixTimestampUtc(string? timestamp)
        {
            if (!string.IsNullOrWhiteSpace(timestamp)
                &&
                long.TryParse(timestamp, out long result))
            {
                return FromUnixTimestampUtc(result);
            }
            return null;
        }

        public static DateTime FromUnixTimestampUtc(long timestamp) => DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime;

        public static DateTime? FromUnixTimestampLocal(string? timestamp)
        {
            if (!string.IsNullOrWhiteSpace(timestamp)
                &&
                long.TryParse(timestamp, out long result))
            {
                return FromUnixTimestampLocal(result);
            }
            return null;
        }

        public static DateTime FromUnixTimestampLocal(long timestamp) => DateTimeOffset.FromUnixTimeSeconds(timestamp).LocalDateTime;
    }
}
