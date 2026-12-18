// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public sealed class XtreamLiveProviderService : ILiveProviderService
    {
        private readonly IXtreamService _xtreamService;

        public XtreamLiveProviderService(IXtreamService xtreamService)
        {
            _xtreamService = xtreamService;
        }

        public IptvServiceType ServiceType => IptvServiceType.Xtream;

        public Task<IOperationResult<SubscriptionInfo?>> AuthenticateAsync(IptvServiceAccount serviceAccount) =>
            _xtreamService.AuthenticateAsync(serviceAccount);

        public Task<IOperationResult<List<LiveCategory>?>> GetLiveCategoriesAsync() =>
            _xtreamService.GetLiveCategoriesAsync();

        public Task<IOperationResult<List<LiveStream>?>> GetLiveStreamsAsync() =>
            _xtreamService.GetLiveStreamsAsync();

        public Task<IOperationResult<string>> GetLiveStreamUrlAsync(LiveStream liveStream) =>
            _xtreamService.GetLiveStreamUrlAsync(liveStream);

        public Task<IOperationResult> GetXmlTvAsync(
            Func<Stream, CancellationToken, Task> readAsync,
            CancellationToken cancellationToken = default) =>
            _xtreamService.GetXmlTvAsync(readAsync, cancellationToken);
    }
}
