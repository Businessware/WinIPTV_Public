// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Domain
{
    public class ImageCacheEntry : Entity
    {
        public required string Source { get; set; }

        public required string SourceKey { get; set; }

        public required string ImageType { get; set; }

        public required string OriginalUrl { get; set; }

        public required string LocalPath { get; set; }

        public string? ContentType { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime LastAccessedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? LastValidatedAtUtc { get; set; }

        public DateTime? FailedAtUtc { get; set; }

        public int FailureCount { get; set; }
    }
}
