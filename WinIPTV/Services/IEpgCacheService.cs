// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public interface IEpgCacheService
    {
        public event Action? EpgCacheUpdated;

        public Task StartAsync(CancellationToken cancellationToken = default);
        public Task StopAsync();
        public Task<IOperationResult> RefreshAsync(CancellationToken cancellationToken = default);
        public Task<IOperationResult> CacheShortEpgAsync(
            LiveStream liveStream,
            IEnumerable<ShortEpg>? listings,
            CancellationToken cancellationToken = default);
        public Task<List<EpgProgram>> GetProgramsAsync(
            LiveStream liveStream,
            DateTime fromUtc,
            DateTime toUtc,
            CancellationToken cancellationToken = default);
        public Task<EpgProgram?> GetCurrentProgramAsync(
            LiveStream liveStream,
            CancellationToken cancellationToken = default);
    }
}
