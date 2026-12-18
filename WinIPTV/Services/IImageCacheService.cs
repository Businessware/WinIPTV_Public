// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Services
{
    public interface IImageCacheService
    {
        Task<string?> GetOrCacheImageAsync(
            string source,
            string sourceKey,
            string imageType,
            string imageUrl,
            CancellationToken cancellationToken = default);
    }
}
