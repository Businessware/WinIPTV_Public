// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.EntityFrameworkCore;
using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public class ReplaceableRepository<T> : IRepository<T> where T : Entity
    {
        protected AppDbContext Context { get; }
        protected DbSet<T> DbSet { get; }

        public ReplaceableRepository(AppDbContext context)
        {
            Context = context;
            DbSet = context.Set<T>();
        }

        public async Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await DbSet.AsNoTracking().ToListAsync(cancellationToken);
        }

        public IQueryable<T> StreamAllAsync() => DbSet.AsNoTracking().AsQueryable();

        private const string ResetAutoIncrementSql = "DELETE FROM sqlite_sequence WHERE name='{0}';";

        public async Task ReplaceAllAsync(
            IEnumerable<T> newData, IEnumerable<T>? defaultData = null, CancellationToken cancellationToken = default)
        {
            DbSet.RemoveRange(DbSet);
            _ = await Context.SaveChangesAsync(cancellationToken);

            string? tableName = Context.Model.FindEntityType(typeof(T))!.GetTableName();
            if (tableName != null)
            {
                string resetAutoIncrementSql = string.Format(ResetAutoIncrementSql, tableName);
                _ = await Context.Database.ExecuteSqlRawAsync(resetAutoIncrementSql, cancellationToken);
            }

            if (defaultData != null)
            {
                await DbSet.AddRangeAsync(defaultData, cancellationToken);
            }

            await DbSet.AddRangeAsync(newData, cancellationToken);
            _ = await Context.SaveChangesAsync(cancellationToken);
        }

        public async Task<int> GetTotalCountAsync()
        {
            return await DbSet.CountAsync();
        }
    }
}

