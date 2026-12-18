// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WinIPTV.Domain
{
    public class AppDbContext : DbContext
    {
        public DbSet<IptvServiceAccount> IptvServiceAccounts { get; set; }
        public DbSet<AppUserPreferences> Preferences { get; set; }
        public DbSet<LiveCategory> LiveCategories { get; set; }
        public DbSet<VodCategory> VodCategories { get; set; }
        public DbSet<SeriesCategory> SeriesCategories { get; set; }
        public DbSet<LiveStream> LiveStreams { get; set; }
        public DbSet<VodStream> VodStreams { get; set; }
        public DbSet<SeriesItem> SeriesItems { get; set; }
        public DbSet<SeriesEpisode> SeriesEpisodes { get; set; }
        public DbSet<SeriesEpisodeProgress> SeriesEpisodeProgress { get; set; }
        public DbSet<EpgChannel> EpgChannels { get; set; }
        public DbSet<EpgProgram> EpgPrograms { get; set; }
        public DbSet<ImageCacheEntry> ImageCacheEntries { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var intListToJsonConverter = new ValueConverter<List<long>, string>(
                v => JsonSerializer.Serialize(v, JsonSerializerOptions.Default),
                v => JsonSerializer.Deserialize<List<long>>(v, JsonSerializerOptions.Default) ?? new List<long>());

            var intListValueComparer = new ValueComparer<List<long>>(
                (c1, c2) => c1!.SequenceEqual(c2!),
                c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                c => c.ToList());

            _ = modelBuilder.Entity<LiveStream>()
                .Property(e => e.CategoryIds)
                .HasConversion(intListToJsonConverter, intListValueComparer);

            var protectedPasswordConverter = new ValueConverter<string, string>(
                v => ProtectPassword(v),
                v => UnprotectPassword(v));

            var protectedOptionalStringConverter = new ValueConverter<string?, string?>(
                v => ProtectOptionalString(v),
                v => UnprotectOptionalString(v));

            _ = modelBuilder.Entity<IptvServiceAccount>()
                .ToTable("IptvServiceAccounts");

            _ = modelBuilder.Entity<IptvServiceAccount>()
                .Property(e => e.Password)
                .HasConversion(protectedPasswordConverter);

            _ = modelBuilder.Entity<AppUserPreferences>()
                .Property(e => e.TmdbApiKey)
                .HasConversion(protectedOptionalStringConverter);

            _ = modelBuilder.Entity<AppUserPreferences>()
                .Property(e => e.ImageCacheMaxSizeMb)
                .HasDefaultValue(AppUserPreferences.DefaultImageCacheMaxSizeMb);

            _ = modelBuilder.Entity<IptvServiceAccount>()
                .Property(e => e.EpgOffsetMinutes)
                .HasDefaultValue(-60);

            _ = modelBuilder.Entity<IptvServiceAccount>()
                .HasIndex(e => e.IsActive);

            _ = modelBuilder.Entity<LiveCategory>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.CategoryId });

            _ = modelBuilder.Entity<VodCategory>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.CategoryId });

            _ = modelBuilder.Entity<SeriesCategory>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.CategoryId });

            _ = modelBuilder.Entity<LiveStream>()
                .HasIndex(e => e.LastPlayedAt);

            _ = modelBuilder.Entity<LiveStream>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.StreamId })
                .IsUnique();

            _ = modelBuilder.Entity<VodStream>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.StreamId })
                .IsUnique();

            _ = modelBuilder.Entity<VodStream>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.CategoryId });

            _ = modelBuilder.Entity<VodStream>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.IsFavorite });

            _ = modelBuilder.Entity<VodStream>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.IsViewed });

            _ = modelBuilder.Entity<VodStream>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.LastWatchedAtUtc });

            _ = modelBuilder.Entity<SeriesItem>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.SeriesId })
                .IsUnique();

            _ = modelBuilder.Entity<SeriesEpisode>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.SeriesItemId, e.SeasonNumber, e.EpisodeNumber });

            _ = modelBuilder.Entity<SeriesEpisode>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.SeriesId });

            _ = modelBuilder.Entity<SeriesEpisode>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.EpisodeId })
                .IsUnique();

            _ = modelBuilder.Entity<SeriesItem>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.CategoryId });

            _ = modelBuilder.Entity<SeriesItem>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.IsFavorite });

            _ = modelBuilder.Entity<SeriesItem>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.IsViewed });

            _ = modelBuilder.Entity<SeriesEpisodeProgress>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.SeriesItemId, e.SeasonNumber, e.EpisodeNumber })
                .IsUnique();

            _ = modelBuilder.Entity<SeriesEpisodeProgress>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.SeriesId });

            _ = modelBuilder.Entity<SeriesEpisodeProgress>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.SeriesItemId, e.IsViewed });

            _ = modelBuilder.Entity<SeriesEpisodeProgress>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.SeriesItemId, e.LastWatchedAtUtc });

            _ = modelBuilder.Entity<EpgChannel>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.ChannelId })
                .IsUnique();

            _ = modelBuilder.Entity<EpgProgram>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.ChannelId });

            _ = modelBuilder.Entity<EpgProgram>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.StreamId });

            _ = modelBuilder.Entity<EpgProgram>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.StreamId, e.StartUtc, e.EndUtc });

            _ = modelBuilder.Entity<EpgProgram>()
                .HasIndex(e => new { e.IptvServiceAccountId, e.ChannelId, e.StartUtc, e.EndUtc });

            _ = modelBuilder.Entity<ImageCacheEntry>()
                .HasIndex(e => new { e.Source, e.SourceKey, e.ImageType })
                .IsUnique();

            _ = modelBuilder.Entity<ImageCacheEntry>()
                .HasIndex(e => e.LastAccessedAtUtc);
        }

        private const string ProtectedPasswordPrefix = "dpapi:";

        private static string ProtectPassword(string value)
        {
            if (string.IsNullOrEmpty(value) || value.StartsWith(ProtectedPasswordPrefix, StringComparison.Ordinal))
            {
                return value;
            }

            var encrypted = ProtectedData.Protect(
                Encoding.UTF8.GetBytes(value),
                optionalEntropy: null,
                DataProtectionScope.CurrentUser);

            return ProtectedPasswordPrefix + Convert.ToBase64String(encrypted);
        }

        private static string UnprotectPassword(string value)
        {
            if (string.IsNullOrEmpty(value)
                || !value.StartsWith(ProtectedPasswordPrefix, StringComparison.Ordinal))
            {
                return value;
            }

            try
            {
                var encrypted = Convert.FromBase64String(value[ProtectedPasswordPrefix.Length..]);
                var decrypted = ProtectedData.Unprotect(
                    encrypted,
                    optionalEntropy: null,
                    DataProtectionScope.CurrentUser);

                return Encoding.UTF8.GetString(decrypted);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string? ProtectOptionalString(string? value) =>
            string.IsNullOrEmpty(value) ? value : ProtectPassword(value);

        private static string? UnprotectOptionalString(string? value) =>
            string.IsNullOrEmpty(value) ? value : UnprotectPassword(value);
    }
}
