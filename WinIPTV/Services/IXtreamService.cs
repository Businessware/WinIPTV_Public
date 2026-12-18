// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public interface IXtreamService
    {
        public Task<IOperationResult<SubscriptionInfo?>> AuthenticateAsync(IptvServiceAccount serviceAccount);
        public Task<IOperationResult<List<LiveCategory>?>> GetLiveCategoriesAsync();
        public Task<IOperationResult<List<VodCategory>?>> GetVodCategoriesAsync();
        public Task<IOperationResult<List<SeriesCategory>?>> GetSeriesCategoriesAsync();
        public Task<IOperationResult<List<LiveStream>?>> GetLiveStreamsAsync();
        public Task<IOperationResult<List<VodStream>?>> GetVodStreamsAsync();
        public Task<IOperationResult<VodInfo?>> GetVodInfoAsync(VodStream vodStream);
        public Task<IOperationResult<List<SeriesItem>?>> GetSeriesItemsAsync();
        public Task<IOperationResult<SeriesInfo?>> GetSeriesInfoAsync(SeriesItem seriesItem);
        public Task<IOperationResult<SeasonInfo?>> GetSeasonInfoAsync(SeriesInfo seriesInfo, int seasonNumber);
        public Task<IOperationResult<EpisodeStream?>> GetEpisodeStreamAsync(SeriesInfo seriesInfo, SeasonInfo seasonInfo, int episodeNumber);
        public Task<IOperationResult<string>> GetLiveStreamUrlAsync(LiveStream liveStream);
        public Task<IOperationResult<string>> GetVodStreamUrlAsync(VodStream vodStream);
        public Task<IOperationResult<string>> GetEpisodeStreamUrlAsync(EpisodeStream episodeItem);
        public Task<IOperationResult<ShortEpgEntries?>> GetShortEpgAsync(LiveStream liveStream);
        public Task<IOperationResult<SimpleDataTableEpgEntries?>> GetFullEpgAsync(LiveStream liveStream);
        public Task<IOperationResult> GetXmlTvAsync(
            Func<Stream, CancellationToken, Task> readAsync,
            CancellationToken cancellationToken = default);
    }
}
