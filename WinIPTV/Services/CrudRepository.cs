// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.EntityFrameworkCore;
using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public class CrudRepository<T> : ReplaceableRepository<T>, ICrudRepository<T> where T : Entity
    {
        public CrudRepository(AppDbContext context) : base(context) { }

        public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default) => await DbSet.FindAsync([id], cancellationToken);

        public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            _ = await DbSet.AddAsync(entity, cancellationToken);
            _ = await Context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(T entity, CancellationToken cancellationToken = default)
        {
            Context.Entry(entity).State = EntityState.Modified;
            _ = await Context.SaveChangesAsync(cancellationToken);
        }

        public async Task ReplaceAsync(T entity, CancellationToken cancellationToken = default)
        {
            Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<T>? existingEntity = Context.ChangeTracker.Entries<T>()
                .FirstOrDefault(e => e.Entity.Id == entity.Id);
            if (existingEntity != null)
            {
                // Detach the currently tracked instance
                existingEntity.State = EntityState.Detached;
            }
            // Now attach the new instance (e.g., from form, API, etc.)
            _ = Context.Attach(entity);
            // Mark it as Modified if you're updating it
            Context.Entry(entity).State = EntityState.Modified;
            // Save changes if needed
            _ = await Context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(object id, CancellationToken cancellationToken = default)
        {
            T? entity = await GetByIdAsync(id, cancellationToken);
            if (entity is not null)
            {
                _ = DbSet.Remove(entity);
                _ = await Context.SaveChangesAsync(cancellationToken);
            }
        }
    }

}
