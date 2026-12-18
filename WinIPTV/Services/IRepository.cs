// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public interface IRepository<T> where T : Entity
    {
        public Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default);
        public Task ReplaceAllAsync(IEnumerable<T> newData, IEnumerable<T>? defaultData = null,
            CancellationToken cancellationToken = default);
        public IQueryable<T> StreamAllAsync();
        public Task<int> GetTotalCountAsync();
    }
}
