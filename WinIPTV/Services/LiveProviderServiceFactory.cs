// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public sealed class LiveProviderServiceFactory
    {
        private readonly Dictionary<IptvServiceType, ILiveProviderService> _providers;

        public LiveProviderServiceFactory(IEnumerable<ILiveProviderService> providers)
        {
            _providers = providers.ToDictionary(provider => provider.ServiceType);
        }

        public ILiveProviderService GetProvider(IptvServiceAccount serviceAccount)
        {
            if (_providers.TryGetValue(serviceAccount.ServiceType, out var provider))
            {
                return provider;
            }

            throw new NotSupportedException(
                $"IPTV service type '{serviceAccount.ServiceType}' is not supported.");
        }
    }
}
