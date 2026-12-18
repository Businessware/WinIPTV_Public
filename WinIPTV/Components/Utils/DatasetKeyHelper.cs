// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text;

namespace WinIPTV.Components.Utils
{
    public static class DatasetKeyHelper
    {
        // Tokens used to keep keys stable and explicit
        public const string NullToken = "(null)";
        public const string NoneToken = "(none)";

        /// <summary>
        /// Build a stable key from a prefix and parts.
        /// Recommended usage:
        ///   DatasetKeyHelper.BuildKey("live-streams",
        ///       ("categoryId", categoryId),
        ///       ("filter", streamFilter));
        /// Produces: "live-streams|categoryid=123|filter=sport"
        /// </summary>
        public static string BuildKey(string prefix, params (string name, string? value)[] parts)
        {
            var pfx = Normalize(prefix);
            if (string.IsNullOrWhiteSpace(pfx))
            {
                pfx = NoneToken;
            }

            if (parts is null || parts.Length == 0)
            {
                return pfx;
            }

            var sb = new StringBuilder();
            sb.Append(pfx);

            foreach (var (name, value) in parts)
            {
                sb.Append('|');
                sb.Append(Normalize(name));
                sb.Append('=');
                sb.Append(Normalize(value));
            }

            return sb.ToString();
        }

        /// <summary>
        /// Build a stable key from raw segments (no names).
        /// Useful for quick keys, but prefer BuildKey(prefix, ("name", value)...) for clarity.
        /// Example:
        ///   BuildSegments("live-categories", categoryFilter)
        /// Produces: "live-categories|(null)" or "live-categories|news"
        /// </summary>
        public static string BuildSegments(params string?[] segments)
        {
            if (segments is null || segments.Length == 0)
            {
                return NoneToken;
            }

            var sb = new StringBuilder();

            for (int i = 0; i < segments.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append('|');
                }

                sb.Append(Normalize(segments[i]));
            }

            return sb.ToString();
        }

        /// <summary>
        /// Build a stable localStorage key from a prefix + dataset key.
        /// Example:
        ///   BuildStorageKey("liveStreamsScrollPos", datasetKey)
        /// Produces: "livestreamsscrollpos|live-streams|categoryid=123|filter=sport"
        /// </summary>
        public static string BuildStorageKey(string keyPrefix, string datasetKey)
            => $"{Normalize(keyPrefix)}|{Normalize(datasetKey)}";

        private static string Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return NullToken;
            }

            var s = value.Trim().ToLowerInvariant();

            // Collapse runs of whitespace to a single space
            var sb = new StringBuilder(s.Length);
            bool prevWs = false;

            foreach (var ch in s)
            {
                if (char.IsWhiteSpace(ch))
                {
                    if (!prevWs)
                    {
                        sb.Append(' ');
                        prevWs = true;
                    }
                }
                else
                {
                    sb.Append(ch);
                    prevWs = false;
                }
            }

            return sb.ToString();
        }
    }
}
