// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public interface ILiveProviderService
    {
        IptvServiceType ServiceType { get; }

        Task<IOperationResult<SubscriptionInfo?>> AuthenticateAsync(IptvServiceAccount serviceAccount);

        Task<IOperationResult<List<LiveCategory>?>> GetLiveCategoriesAsync();

        Task<IOperationResult<List<LiveStream>?>> GetLiveStreamsAsync();

        Task<IOperationResult<string>> GetLiveStreamUrlAsync(LiveStream liveStream);

        Task<IOperationResult> GetXmlTvAsync(
            Func<Stream, CancellationToken, Task> readAsync,
            CancellationToken cancellationToken = default);
    }
}
