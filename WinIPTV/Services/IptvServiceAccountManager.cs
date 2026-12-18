// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public sealed class IptvServiceAccountManager
    {
        private readonly ICrudRepository<IptvServiceAccount> _accounts;
        private readonly AppDbContext _db;
        private readonly LiveProviderServiceFactory _liveProviderFactory;
        private readonly IEpgCacheService _epgCacheService;
        private readonly NativePlayerBridge _player;
        private readonly AppState _appState;
        private readonly ILogger<IptvServiceAccountManager> _logger;

        public IptvServiceAccountManager(
            ICrudRepository<IptvServiceAccount> accounts,
            AppDbContext db,
            LiveProviderServiceFactory liveProviderFactory,
            IEpgCacheService epgCacheService,
            NativePlayerBridge player,
            AppState appState,
            ILogger<IptvServiceAccountManager> logger)
        {
            _accounts = accounts;
            _db = db;
            _liveProviderFactory = liveProviderFactory;
            _epgCacheService = epgCacheService;
            _player = player;
            _appState = appState;
            _logger = logger;
        }

        public Task<List<IptvServiceAccount>> GetAccountsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_accounts.StreamAllAsync()
                .OrderByDescending(account => account.IsActive)
                .ThenBy(account => account.FriendlyName)
                .ToList());

        public async Task<IptvServiceAccount?> GetStartupAccountAsync(
            CancellationToken cancellationToken = default)
        {
            var accounts = await GetAccountsAsync(cancellationToken);
            return accounts.FirstOrDefault(account => account.IsActive) ?? accounts.FirstOrDefault();
        }

        public async Task SaveAsync(
            IptvServiceAccount account,
            CancellationToken cancellationToken = default)
        {
            account.ServiceUrl = account.ServiceType == IptvServiceType.Xtream
                ? account.ServiceUrl.Trim().TrimEnd('/')
                : account.ServiceUrl.Trim();
            account.Username = account.Username.Trim();
            account.FriendlyName = account.FriendlyName.Trim();
            account.EpgSourceUrl = string.IsNullOrWhiteSpace(account.EpgSourceUrl)
                ? null
                : account.EpgSourceUrl.Trim();

            if (account.ServiceType == IptvServiceType.M3uPlaylist)
            {
                account.Username = string.Empty;
                account.Password = string.Empty;
                account.SubscriptionExpiryDate = null;
            }

            if (account.Id == 0)
            {
                if (!await _accounts.StreamAllAsync().AnyAsync(cancellationToken))
                {
                    account.IsActive = true;
                }

                account.CreatedAtUtc = DateTime.UtcNow;
                await _accounts.AddAsync(account, cancellationToken);
            }
            else
            {
                await _accounts.ReplaceAsync(account, cancellationToken);
            }
        }

        public async Task<IOperationResult<SubscriptionInfo?>> ActivateAsync(
            int accountId,
            CancellationToken cancellationToken = default)
        {
            var accounts = await GetAccountsAsync(cancellationToken);
            var selected = accounts.FirstOrDefault(account => account.Id == accountId);
            if (selected is null)
            {
                return new ErrorResult<SubscriptionInfo?>("IPTV service account not found");
            }

            try
            {
                await _player.PrepareForPageNavigationAsync();
                await _epgCacheService.StopAsync();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Ignoring playback cleanup error while switching IPTV service");
            }

            foreach (var account in accounts)
            {
                var shouldBeActive = account.Id == selected.Id;
                if (account.IsActive != shouldBeActive)
                {
                    account.IsActive = shouldBeActive;
                    await _accounts.ReplaceAsync(account, cancellationToken);
                }
            }

            _appState.ResetAuthentication();
            _appState.CurrentService = selected;

            var provider = _liveProviderFactory.GetProvider(selected);
            var result = await provider.AuthenticateAsync(selected);
            _appState.SubscriptionInfo = result.Value;
            _appState.IsUserAuthenticated = result.Success;
            _appState.AuthenticationCompleted = true;

            if (result.Success)
            {
                selected.LastAuthenticatedAtUtc = DateTime.UtcNow;
                selected.SubscriptionExpiryDate = selected.ServiceType == IptvServiceType.Xtream
                    ? result.Value?.ExpiryDate
                    : null;
                selected.IsActive = true;
                await _accounts.ReplaceAsync(selected, cancellationToken);
                if (selected.ServiceType == IptvServiceType.Xtream)
                {
                    await _epgCacheService.StartAsync(cancellationToken);
                }
            }

            return result;
        }

        public async Task DeleteAsync(
            int accountId,
            CancellationToken cancellationToken = default)
        {
            var account = await _accounts.GetByIdAsync(accountId, cancellationToken);
            if (account is null)
            {
                return;
            }

            var wasActive = account.IsActive;
            await DeleteServiceDataAsync(accountId, cancellationToken);
            await _accounts.DeleteAsync(accountId, cancellationToken);

            if (!wasActive)
            {
                return;
            }

            var next = await GetStartupAccountAsync(cancellationToken);
            if (next is null)
            {
                _appState.ResetAuthentication();
                _appState.AuthenticationCompleted = true;
                return;
            }

            await ActivateAsync(next.Id, cancellationToken);
        }

        private async Task DeleteServiceDataAsync(
            int accountId,
            CancellationToken cancellationToken)
        {
            await _db.LiveCategories
                .Where(category => category.IptvServiceAccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken);
            await _db.LiveStreams
                .Where(stream => stream.IptvServiceAccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken);
            await _db.EpgChannels
                .Where(channel => channel.IptvServiceAccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken);
            await _db.EpgPrograms
                .Where(program => program.IptvServiceAccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken);
            await _db.VodCategories
                .Where(category => category.IptvServiceAccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken);
            await _db.VodStreams
                .Where(stream => stream.IptvServiceAccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken);
            await _db.SeriesCategories
                .Where(category => category.IptvServiceAccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken);
            await _db.SeriesItems
                .Where(series => series.IptvServiceAccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken);
            await _db.SeriesEpisodes
                .Where(episode => episode.IptvServiceAccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}
