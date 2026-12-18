// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WinIPTV.Domain;
using WinIPTV.Properties;

namespace WinIPTV.Services
{
    public sealed class ImageCacheService : IImageCacheService, IDisposable
    {
        private const string CacheHost = "https://cachefiles";
        private const long BytesPerMegabyte = 1024L * 1024L;
        private readonly AppDbContext _db;
        private readonly AppState _appState;
        private readonly ILogger<ImageCacheService> _logger;
        private readonly HttpClient _httpClient = new();
        private readonly string _cacheRootPath;

        public ImageCacheService(
            AppDbContext db,
            AppState appState,
            ILogger<ImageCacheService> logger)
        {
            _db = db;
            _appState = appState;
            _logger = logger;
            _cacheRootPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AssemblyInfo.Product!,
                "Cache");
        }

        public async Task<string?> GetOrCacheImageAsync(
            string source,
            string sourceKey,
            string imageType,
            string imageUrl,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(source)
                || string.IsNullOrWhiteSpace(sourceKey)
                || string.IsNullOrWhiteSpace(imageType)
                || string.IsNullOrWhiteSpace(imageUrl))
            {
                return null;
            }

            var normalizedSource = source.Trim().ToLowerInvariant();
            var normalizedImageType = imageType.Trim().ToLowerInvariant();
            var normalizedSourceKey = sourceKey.Trim();
            var entry = await _db.ImageCacheEntries
                .FirstOrDefaultAsync(
                    e => e.Source == normalizedSource
                        && e.SourceKey == normalizedSourceKey
                        && e.ImageType == normalizedImageType,
                    cancellationToken);

            if (entry is not null && CachedFileExists(entry.LocalPath))
            {
                entry.LastAccessedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync(cancellationToken);
                return ToCacheUrl(entry.LocalPath);
            }

            try
            {
                var cachedPath = await DownloadImageAsync(
                    normalizedSource,
                    normalizedSourceKey,
                    normalizedImageType,
                    imageUrl,
                    cancellationToken);
                if (cachedPath is null)
                {
                    await RecordFailureAsync(entry, normalizedSource, normalizedSourceKey, normalizedImageType, imageUrl, cancellationToken);
                    return null;
                }

                if (entry is null)
                {
                    entry = new ImageCacheEntry
                    {
                        Source = normalizedSource,
                        SourceKey = normalizedSourceKey,
                        ImageType = normalizedImageType,
                        OriginalUrl = imageUrl,
                        LocalPath = cachedPath.RelativePath,
                        ContentType = cachedPath.ContentType,
                        CreatedAtUtc = DateTime.UtcNow,
                        LastAccessedAtUtc = DateTime.UtcNow,
                        LastValidatedAtUtc = DateTime.UtcNow
                    };
                    _ = await _db.ImageCacheEntries.AddAsync(entry, cancellationToken);
                }
                else
                {
                    entry.OriginalUrl = imageUrl;
                    entry.LocalPath = cachedPath.RelativePath;
                    entry.ContentType = cachedPath.ContentType;
                    entry.LastAccessedAtUtc = DateTime.UtcNow;
                    entry.LastValidatedAtUtc = DateTime.UtcNow;
                    entry.FailedAtUtc = null;
                    entry.FailureCount = 0;
                }

                await _db.SaveChangesAsync(cancellationToken);
                await EnforceCacheLimitAsync(cancellationToken);
                return ToCacheUrl(entry.LocalPath);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Image cache download failed for source {Source} type {ImageType}", normalizedSource, normalizedImageType);
                await RecordFailureAsync(entry, normalizedSource, normalizedSourceKey, normalizedImageType, imageUrl, cancellationToken);
                return null;
            }
        }

        private async Task<CachedImage?> DownloadImageAsync(
            string source,
            string sourceKey,
            string imageType,
            string imageUrl,
            CancellationToken cancellationToken)
        {
            using var response = await _httpClient.GetAsync(imageUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var contentType = response.Content.Headers.ContentType?.MediaType;
            if (contentType is null || !contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var extension = GetExtension(contentType, imageUrl);
            var relativeDirectory = Path.Combine("Images", imageType);
            var fileName = $"{HashKey($"{source}|{sourceKey}|{imageType}|{imageUrl}")}{extension}";
            var relativePath = Path.Combine(relativeDirectory, fileName);
            var absoluteDirectory = Path.Combine(_cacheRootPath, relativeDirectory);
            var absolutePath = Path.Combine(_cacheRootPath, relativePath);
            var tempPath = absolutePath + ".tmp";

            _ = Directory.CreateDirectory(absoluteDirectory);
            await using (var input = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var output = File.Create(tempPath))
            {
                await input.CopyToAsync(output, cancellationToken);
            }

            var fileInfo = new FileInfo(tempPath);
            if (!fileInfo.Exists || fileInfo.Length < 128)
            {
                File.Delete(tempPath);
                return null;
            }

            if (File.Exists(absolutePath))
            {
                File.Delete(absolutePath);
            }

            File.Move(tempPath, absolutePath);
            return new CachedImage(relativePath, contentType);
        }

        private async Task EnforceCacheLimitAsync(CancellationToken cancellationToken)
        {
            var maxCacheBytes = GetMaxCacheBytes();
            if (maxCacheBytes <= 0)
            {
                return;
            }

            var entries = await _db.ImageCacheEntries
                .Where(entry => entry.LocalPath != string.Empty)
                .OrderBy(entry => entry.LastAccessedAtUtc)
                .ToListAsync(cancellationToken);
            var cachedEntries = entries
                .Select(entry => new CacheFileEntry(entry, GetCachedFileInfo(entry.LocalPath)))
                .Where(entry => entry.File is { Exists: true })
                .ToList();
            var totalBytes = cachedEntries.Sum(entry => entry.File!.Length);
            if (totalBytes <= maxCacheBytes)
            {
                return;
            }

            foreach (var cachedEntry in cachedEntries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (totalBytes <= maxCacheBytes)
                {
                    break;
                }

                try
                {
                    var file = cachedEntry.File!;
                    var fileSize = file.Length;
                    file.Delete();
                    _db.ImageCacheEntries.Remove(cachedEntry.Entry);
                    totalBytes -= fileSize;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Image cache pruning failed for type {ImageType}", cachedEntry.Entry.ImageType);
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        private async Task RecordFailureAsync(
            ImageCacheEntry? entry,
            string source,
            string sourceKey,
            string imageType,
            string imageUrl,
            CancellationToken cancellationToken)
        {
            if (entry is null)
            {
                entry = new ImageCacheEntry
                {
                    Source = source,
                    SourceKey = sourceKey,
                    ImageType = imageType,
                    OriginalUrl = imageUrl,
                    LocalPath = string.Empty,
                    CreatedAtUtc = DateTime.UtcNow,
                    LastAccessedAtUtc = DateTime.UtcNow
                };
                _ = await _db.ImageCacheEntries.AddAsync(entry, cancellationToken);
            }

            entry.FailedAtUtc = DateTime.UtcNow;
            entry.FailureCount++;
            await _db.SaveChangesAsync(cancellationToken);
        }

        private bool CachedFileExists(string relativePath)
            => GetCachedFileInfo(relativePath)?.Exists == true;

        private FileInfo? GetCachedFileInfo(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            var fullPath = Path.GetFullPath(Path.Combine(_cacheRootPath, relativePath));
            var rootPath = Path.GetFullPath(_cacheRootPath);
            return fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase)
                ? new FileInfo(fullPath)
                : null;
        }

        private long GetMaxCacheBytes()
        {
            var maxSizeMb = _appState.Preferences?.ImageCacheMaxSizeMb
                ?? AppUserPreferences.DefaultImageCacheMaxSizeMb;
            return Math.Max(1, maxSizeMb) * BytesPerMegabyte;
        }

        private static string ToCacheUrl(string relativePath) =>
            $"{CacheHost}/{relativePath.Replace('\\', '/')}";

        private static string HashKey(string value)
        {
            var bytes = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        private static string GetExtension(string contentType, string imageUrl)
        {
            return contentType.ToLowerInvariant() switch
            {
                "image/jpeg" => ".jpg",
                "image/png" => ".png",
                "image/webp" => ".webp",
                _ => Path.GetExtension(new Uri(imageUrl).AbsolutePath) is { Length: > 0 } ext ? ext : ".img"
            };
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }

        private sealed record CachedImage(string RelativePath, string ContentType);

        private sealed record CacheFileEntry(ImageCacheEntry Entry, FileInfo? File);
    }
}
