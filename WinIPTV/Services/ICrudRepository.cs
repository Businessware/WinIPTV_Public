// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public interface ICrudRepository<T> : IRepository<T> where T : Entity
    {
        public Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default);
        public Task AddAsync(T entity, CancellationToken cancellationToken = default);
        public Task UpdateAsync(T entity, CancellationToken cancellationToken = default);
        public Task ReplaceAsync(T entity, CancellationToken cancellationToken = default);
        public Task DeleteAsync(object id, CancellationToken cancellationToken = default);
    }
}
