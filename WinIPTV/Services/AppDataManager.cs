// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public class AppDataManager
    {
        private readonly IServiceProvider _serviceProvider;

        public AppDataManager(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

        public async Task<IOperationResult> UpdateLiveData()
        {
            try
            {
                AppState appState = _serviceProvider.GetRequiredService<AppState>();
                var currentService = appState.CurrentService;
                var serviceId = currentService?.Id ?? 0;
                if (serviceId == 0)
                {
                    return new ErrorResult("No active IPTV service selected");
                }

                var providerFactory = _serviceProvider.GetRequiredService<LiveProviderServiceFactory>();
                var provider = providerFactory.GetProvider(currentService!);

                IOperationResult<List<LiveCategory>?> catResult = await provider.GetLiveCategoriesAsync();
                if (catResult.Success)
                {
                    List<LiveCategory>? categories = catResult.Value;
                    if (categories != null && categories.Count > 0)
                    {
                        IOperationResult<List<LiveStream>?> strmResult = await provider.GetLiveStreamsAsync();
                        if (strmResult.Success)
                        {
                            int allCount = 0;
                            int favCount = 0;
                            List<LiveStream>? streams = strmResult.Value;
                            if (streams != null && streams.Count > 0)
                            {
                                var db = _serviceProvider.GetRequiredService<AppDbContext>();
                                var existingStreams = await db.LiveStreams
                                    .AsNoTracking()
                                    .Where(s => s.IptvServiceAccountId == serviceId)
                                    .ToListAsync();
                                var existingByStreamId = existingStreams.ToDictionary(s => s.StreamId);

                                foreach (var stream in streams)
                                {
                                    stream.IptvServiceAccountId = serviceId;
                                    if (existingByStreamId.TryGetValue(stream.StreamId, out var existing))
                                    {
                                        stream.IsFavorite = existing.IsFavorite;
                                        stream.LastPlayedAt = existing.LastPlayedAt;
                                    }
                                }

                                categories.ForEach(c =>
                                {
                                    c.StreamCount =
                                        streams.Count(s => s.CategoryId != null && s.CategoryId == c.CategoryId);
                                    allCount += c.StreamCount;
                                    if (c.IsFavorites)
                                    {
                                        c.StreamCount =
                                            streams.Count(s => s.IsFavorite);
                                    }
                                    else if (c.IsHistory)
                                    {
                                        c.StreamCount =
                                            Math.Min(30, streams.Count(s => s.LastPlayedAt.HasValue));
                                    }
                                });
                                favCount = streams.Count(s => s.IsFavorite);

                                IEnumerable<LiveStream> orphanStreams =
                                    streams.Where(s => string.IsNullOrEmpty(s.CategoryId));
                                if (orphanStreams.Any())
                                {
                                    orphanStreams.ToList().ForEach(os => os.CategoryId = string.Empty);
                                    var nullCategory =
                                        new LiveCategory()
                                        {
                                            CategoryId = string.Empty,
                                            CategoryName = "(null)",
                                            StreamCount = orphanStreams.Count()
                                        };
                                    categories.Add(nullCategory);
                                }

                                List<LiveCategory> defaultCategories = [];

                                foreach (StreamCategory.DefaultCategory categoryType
                                    in Enum.GetValues<StreamCategory.DefaultCategory>())
                                {
                                    defaultCategories.Add(
                                        new LiveCategory()
                                        {
                                            IptvServiceAccountId = serviceId,
                                            CategoryId = categoryType.ToString(),
                                            CategoryName = categoryType.ToString()
                                        });

                                    if (categoryType == StreamCategory.DefaultCategory.All)
                                    {
                                        defaultCategories.Last().StreamCount = allCount;
                                    }
                                    else if (categoryType == StreamCategory.DefaultCategory.Favorites)
                                    {
                                        defaultCategories.Last().StreamCount = favCount;
                                    }
                                    else if (categoryType == StreamCategory.DefaultCategory.History)
                                    {
                                        defaultCategories.Last().StreamCount =
                                            Math.Min(30, streams.Count(s => s.LastPlayedAt.HasValue));
                                    }
                                }

                                foreach (var category in categories)
                                {
                                    category.IptvServiceAccountId = serviceId;
                                }

                                await using var transaction = await db.Database.BeginTransactionAsync();

                                await db.LiveCategories
                                    .Where(c => c.IptvServiceAccountId == serviceId)
                                    .ExecuteDeleteAsync();

                                await db.LiveStreams
                                    .Where(s => s.IptvServiceAccountId == serviceId)
                                    .ExecuteDeleteAsync();

                                db.ChangeTracker.Clear();

                                await db.LiveCategories.AddRangeAsync(defaultCategories);
                                await db.LiveCategories.AddRangeAsync(categories);
                                await db.LiveStreams.AddRangeAsync(streams);
                                await db.SaveChangesAsync();
                                await transaction.CommitAsync();

                                await PersistCurrentServiceMetadataAsync(currentService!, db);

                                return new SuccessResult();
                            }
                        }
                    }
                }
                return new ErrorResult("Incomplete Live stream data");
            }
            catch (Exception ex)
            {
                return new FailureResult(ex);
            }
        }

        public async Task<IOperationResult> UpdateVodData()
        {
            try
            {
                AppState appState = _serviceProvider.GetRequiredService<AppState>();
                var currentService = appState.CurrentService;
                var serviceId = currentService?.Id ?? 0;
                if (serviceId == 0)
                {
                    return new ErrorResult("No active IPTV service selected");
                }

                if (currentService!.ServiceType != IptvServiceType.Xtream)
                {
                    return new ErrorResult("Movie data is only available for Xtream services");
                }

                var xtreamService = _serviceProvider.GetRequiredService<IXtreamService>();

                IOperationResult<List<VodCategory>?> catResult = await xtreamService.GetVodCategoriesAsync();
                if (!catResult.Success || catResult.Value is not { Count: > 0 } categories)
                {
                    return new ErrorResult("Incomplete Movie genre data");
                }

                IOperationResult<List<VodStream>?> strmResult = await xtreamService.GetVodStreamsAsync();
                if (!strmResult.Success || strmResult.Value is not { Count: > 0 } streams)
                {
                    return new ErrorResult("Incomplete Movie stream data");
                }

                var db = _serviceProvider.GetRequiredService<AppDbContext>();
                var existingStreams = await db.VodStreams
                    .AsNoTracking()
                    .Where(stream => stream.IptvServiceAccountId == serviceId)
                    .ToListAsync();
                var existingByStreamId = existingStreams.ToDictionary(stream => stream.StreamId);

                foreach (var stream in streams)
                {
                    stream.IptvServiceAccountId = serviceId;
                    stream.CategoryId = string.IsNullOrEmpty(stream.CategoryId)
                        ? string.Empty
                        : stream.CategoryId;
                    stream.ReleaseYear = NormalizeReleaseYear(stream.ReleaseYear, stream.Name);

                    if (existingByStreamId.TryGetValue(stream.StreamId, out var existing))
                    {
                        stream.Id = existing.Id;
                        stream.IsFavorite = existing.IsFavorite;
                        stream.IsViewed = existing.IsViewed;
                        stream.ResumePositionSeconds = existing.ResumePositionSeconds;
                        stream.DurationSeconds = existing.DurationSeconds;
                        stream.LastWatchedAtUtc = existing.LastWatchedAtUtc;
                    }
                }

                var allCount = streams.Count;
                var favCount = streams.Count(stream => stream.IsFavorite);
                var continueWatchingCount = streams.Count(IsContinueWatching);

                foreach (var category in categories)
                {
                    category.IptvServiceAccountId = serviceId;
                    category.StreamCount = streams.Count(stream => stream.CategoryId == category.CategoryId);
                }

                var orphanStreams = streams
                    .Where(stream => string.IsNullOrEmpty(stream.CategoryId))
                    .ToList();
                if (orphanStreams.Count > 0
                    && categories.All(category => !string.IsNullOrEmpty(category.CategoryId)))
                {
                    categories.Add(
                        new VodCategory
                        {
                            IptvServiceAccountId = serviceId,
                            CategoryId = string.Empty,
                            CategoryName = "(null)",
                            StreamCount = orphanStreams.Count
                        });
                }

                var defaultCategories = CreateVodDefaultCategories(
                    serviceId,
                    allCount,
                    favCount,
                    continueWatchingCount);

                await using var transaction = await db.Database.BeginTransactionAsync();

                await db.VodCategories
                    .Where(category => category.IptvServiceAccountId == serviceId)
                    .ExecuteDeleteAsync();

                await db.VodStreams
                    .Where(stream => stream.IptvServiceAccountId == serviceId)
                    .ExecuteDeleteAsync();

                db.ChangeTracker.Clear();

                await db.VodCategories.AddRangeAsync(defaultCategories);
                await db.VodCategories.AddRangeAsync(categories);
                await db.VodStreams.AddRangeAsync(streams);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                return new SuccessResult();
            }
            catch (Exception ex)
            {
                return new FailureResult(ex);
            }
        }

        public async Task<IOperationResult> UpdateSeriesData()
        {
            try
            {
                AppState appState = _serviceProvider.GetRequiredService<AppState>();
                var currentService = appState.CurrentService;
                var serviceId = currentService?.Id ?? 0;
                if (serviceId == 0)
                {
                    return new ErrorResult("No active IPTV service selected");
                }

                if (currentService!.ServiceType != IptvServiceType.Xtream)
                {
                    return new ErrorResult("Series data is only available for Xtream services");
                }

                var xtreamService = _serviceProvider.GetRequiredService<IXtreamService>();

                IOperationResult<List<SeriesCategory>?> catResult = await xtreamService.GetSeriesCategoriesAsync();
                if (!catResult.Success || catResult.Value is not { Count: > 0 } categories)
                {
                    return new ErrorResult("Incomplete Series genre data");
                }

                IOperationResult<List<SeriesItem>?> strmResult = await xtreamService.GetSeriesItemsAsync();
                if (!strmResult.Success || strmResult.Value is not { Count: > 0 } seriesItems)
                {
                    return new ErrorResult("Incomplete Series data");
                }

                var db = _serviceProvider.GetRequiredService<AppDbContext>();
                var existingSeries = await db.SeriesItems
                    .AsNoTracking()
                    .Where(series => series.IptvServiceAccountId == serviceId)
                    .ToListAsync();
                var existingBySeriesId = existingSeries.ToDictionary(series => series.SeriesId);

                foreach (var series in seriesItems)
                {
                    series.IptvServiceAccountId = serviceId;
                    series.CategoryId = string.IsNullOrEmpty(series.CategoryId)
                        ? string.Empty
                        : series.CategoryId;
                    series.ReleaseYear = NormalizeReleaseYear(
                        FirstNonEmpty(series.ReleaseYear, series.ReleaseDate, series.ReleaseDateAlt),
                        series.Name);

                    if (existingBySeriesId.TryGetValue(series.SeriesId, out var existing))
                    {
                        series.Id = existing.Id;
                        series.IsFavorite = existing.IsFavorite;
                        series.IsViewed = existing.IsViewed;
                    }
                }

                var allCount = seriesItems.Count;
                var favCount = seriesItems.Count(series => series.IsFavorite);
                var seriesItemIdBySeriesId = seriesItems
                    .Where(series => series.Id > 0)
                    .ToDictionary(series => series.SeriesId, series => series.Id);
                var continueWatchingProgress = await db.SeriesEpisodeProgress
                    .Where(progress => progress.IptvServiceAccountId == serviceId
                        && (progress.IsViewed || (!progress.IsViewed
                            && progress.ResumePositionSeconds >= VodMovieProgressService.ResumeStartThresholdSeconds)))
                    .ToListAsync();
                var remappedProgress = false;
                foreach (var progress in continueWatchingProgress)
                {
                    if (seriesItemIdBySeriesId.TryGetValue(progress.SeriesId, out var seriesItemId)
                        && progress.SeriesItemId != seriesItemId)
                    {
                        progress.SeriesItemId = seriesItemId;
                        remappedProgress = true;
                    }
                }

                if (remappedProgress)
                {
                    await db.SaveChangesAsync();
                }

                var continueWatchingSeriesIdSet = continueWatchingProgress
                    .Select(progress => progress.SeriesItemId)
                    .Distinct()
                    .ToHashSet();
                var continueWatchingCount = seriesItems.Count(series =>
                    !series.IsViewed && continueWatchingSeriesIdSet.Contains(series.Id));

                foreach (var category in categories)
                {
                    category.IptvServiceAccountId = serviceId;
                    category.StreamCount = seriesItems.Count(series => series.CategoryId == category.CategoryId);
                }

                var orphanSeries = seriesItems
                    .Where(series => string.IsNullOrEmpty(series.CategoryId))
                    .ToList();
                if (orphanSeries.Count > 0
                    && categories.All(category => !string.IsNullOrEmpty(category.CategoryId)))
                {
                    categories.Add(
                        new SeriesCategory
                        {
                            IptvServiceAccountId = serviceId,
                            CategoryId = string.Empty,
                            CategoryName = "(null)",
                            StreamCount = orphanSeries.Count
                        });
                }

                var defaultCategories = CreateSeriesDefaultCategories(
                    serviceId,
                    allCount,
                    favCount,
                    continueWatchingCount);

                await using var transaction = await db.Database.BeginTransactionAsync();

                await db.SeriesCategories
                    .Where(category => category.IptvServiceAccountId == serviceId)
                    .ExecuteDeleteAsync();

                await db.SeriesItems
                    .Where(series => series.IptvServiceAccountId == serviceId)
                    .ExecuteDeleteAsync();

                db.ChangeTracker.Clear();

                await db.SeriesCategories.AddRangeAsync(defaultCategories);
                await db.SeriesCategories.AddRangeAsync(categories);
                await db.SeriesItems.AddRangeAsync(seriesItems);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                return new SuccessResult();
            }
            catch (Exception ex)
            {
                return new FailureResult(ex);
            }
        }

        private static List<VodCategory> CreateVodDefaultCategories(
            int serviceId,
            int allCount,
            int favCount,
            int continueWatchingCount) =>
            [
                new()
                {
                    IptvServiceAccountId = serviceId,
                    CategoryId = VodCategory.DefaultVodCategory.All.ToString(),
                    CategoryName = "All Movies",
                    StreamCount = allCount
                },
                new()
                {
                    IptvServiceAccountId = serviceId,
                    CategoryId = VodCategory.DefaultVodCategory.Favorites.ToString(),
                    CategoryName = "Favorites",
                    StreamCount = favCount
                },
                new()
                {
                    IptvServiceAccountId = serviceId,
                    CategoryId = VodCategory.DefaultVodCategory.ContinueWatching.ToString(),
                    CategoryName = "Continue Watching",
                    StreamCount = continueWatchingCount
                }
            ];

        private static List<SeriesCategory> CreateSeriesDefaultCategories(
            int serviceId,
            int allCount,
            int favCount,
            int continueWatchingCount) =>
            [
                new()
                {
                    IptvServiceAccountId = serviceId,
                    CategoryId = SeriesCategory.DefaultSeriesCategory.All.ToString(),
                    CategoryName = "All Series",
                    StreamCount = allCount
                },
                new()
                {
                    IptvServiceAccountId = serviceId,
                    CategoryId = SeriesCategory.DefaultSeriesCategory.Favorites.ToString(),
                    CategoryName = "Favorites",
                    StreamCount = favCount
                },
                new()
                {
                    IptvServiceAccountId = serviceId,
                    CategoryId = SeriesCategory.DefaultSeriesCategory.ContinueWatching.ToString(),
                    CategoryName = "Continue Watching",
                    StreamCount = continueWatchingCount
                }
            ];

        private static bool IsContinueWatching(VodStream stream) =>
            VodMovieProgressService.CanResume(stream);

        private static string? NormalizeReleaseYear(string? releaseYear, string name)
        {
            if (!string.IsNullOrWhiteSpace(releaseYear))
            {
                var trimmed = releaseYear.Trim();
                return trimmed.Length >= 4 ? trimmed[..4] : trimmed;
            }

            var match = System.Text.RegularExpressions.Regex.Match(
                name,
                @"(?:^|\D)((?:19|20)\d{2})(?:\D|$)");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

        private static async Task PersistCurrentServiceMetadataAsync(
            IptvServiceAccount currentService,
            AppDbContext db)
        {
            if (string.IsNullOrWhiteSpace(currentService.EpgSourceUrl))
            {
                return;
            }

            var persisted = await db.IptvServiceAccounts.FindAsync(currentService.Id);
            if (persisted is null
                || string.Equals(
                    persisted.EpgSourceUrl,
                    currentService.EpgSourceUrl,
                    StringComparison.Ordinal))
            {
                return;
            }

            persisted.EpgSourceUrl = currentService.EpgSourceUrl;
            await db.SaveChangesAsync();
        }
    }
}
