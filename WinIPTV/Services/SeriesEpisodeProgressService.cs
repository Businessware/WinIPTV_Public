// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.EntityFrameworkCore;
using WinIPTV.Domain;

namespace WinIPTV.Services;

public sealed class SeriesEpisodeProgressService
{
    private readonly ICrudRepository<SeriesEpisodeProgress> _progressRepo;
    private readonly ICrudRepository<SeriesItem> _seriesRepo;
    private readonly ICrudRepository<SeriesCategory> _seriesCategoriesRepo;

    public SeriesEpisodeProgressService(
        ICrudRepository<SeriesEpisodeProgress> progressRepo,
        ICrudRepository<SeriesItem> seriesRepo,
        ICrudRepository<SeriesCategory> seriesCategoriesRepo)
    {
        _progressRepo = progressRepo;
        _seriesRepo = seriesRepo;
        _seriesCategoriesRepo = seriesCategoriesRepo;
    }

    public static bool CanResume(SeriesEpisodeProgress? progress) =>
        progress is { IsViewed: false, ResumePositionSeconds: >= VodMovieProgressService.ResumeStartThresholdSeconds };

    public static bool IsViewed(SeriesEpisodeProgress? progress) =>
        progress?.IsViewed == true;

    public static bool IsContinueWatchingProgress(SeriesEpisodeProgress progress) =>
        progress.IsViewed || CanResume(progress);

    public async Task<List<SeriesEpisodeProgress>> GetForSeriesAsync(
        int serviceId,
        int seriesItemId,
        CancellationToken cancellationToken = default)
    {
        if (serviceId <= 0 || seriesItemId <= 0)
        {
            return [];
        }

        return await _progressRepo.StreamAllAsync()
            .Where(progress => progress.IptvServiceAccountId == serviceId
                && progress.SeriesItemId == seriesItemId)
            .ToListAsync(cancellationToken);
    }

    public async Task<SeriesEpisodeProgress?> GetEpisodeProgressAsync(
        int serviceId,
        int seriesItemId,
        int seasonNumber,
        int episodeNumber,
        CancellationToken cancellationToken = default)
    {
        if (serviceId <= 0 || seriesItemId <= 0 || seasonNumber <= 0 || episodeNumber <= 0)
        {
            return null;
        }

        return await _progressRepo.StreamAllAsync()
            .FirstOrDefaultAsync(progress => progress.IptvServiceAccountId == serviceId
                && progress.SeriesItemId == seriesItemId
                && progress.SeasonNumber == seasonNumber
                && progress.EpisodeNumber == episodeNumber,
                cancellationToken);
    }

    public SeriesEpisodeProgress? GetResumeProgress(IEnumerable<SeriesEpisodeProgress> progressItems) =>
        progressItems
            .Where(CanResume)
            .OrderByDescending(progress => progress.LastWatchedAtUtc ?? DateTime.MinValue)
            .FirstOrDefault();

    public SeriesContinueTarget? GetContinueTarget(SeriesInfo seriesInfo, IEnumerable<SeriesEpisodeProgress> progressItems)
    {
        var progressList = progressItems.ToList();
        var resumeProgress = GetResumeProgress(progressList);
        if (resumeProgress is not null)
        {
            return new SeriesContinueTarget(
                resumeProgress.SeasonNumber,
                resumeProgress.EpisodeNumber,
                IsResume: true,
                Progress: resumeProgress);
        }

        var watchedProgress = progressList
            .Where(progress => progress.IsViewed)
            .OrderByDescending(progress => progress.LastWatchedAtUtc ?? DateTime.MinValue)
            .FirstOrDefault();
        if (watchedProgress is null || IsSeriesViewed(seriesInfo, progressList))
        {
            return null;
        }

        var nextEpisode = GetNextUnviewedEpisode(seriesInfo, progressList, watchedProgress.SeasonNumber, watchedProgress.EpisodeNumber);
        return nextEpisode is null
            ? null
            : new SeriesContinueTarget(
                nextEpisode.Value.SeasonNumber,
                nextEpisode.Value.Episode.EpisodeNum,
                IsResume: false,
                Progress: null);
    }

    public async Task SaveProgressAsync(
        SeriesItem series,
        SeriesInfo seriesInfo,
        int seasonNumber,
        EpisodeStream episode,
        double positionSeconds,
        double? durationSeconds,
        bool finished,
        CancellationToken cancellationToken = default)
    {
        if (series.Id <= 0 || series.IptvServiceAccountId <= 0 || seasonNumber <= 0 || episode.EpisodeNum <= 0)
        {
            return;
        }

        var progress = await GetEpisodeProgressAsync(
            series.IptvServiceAccountId,
            series.Id,
            seasonNumber,
            episode.EpisodeNum,
            cancellationToken);
        var isNew = progress is null;
        progress ??= new SeriesEpisodeProgress
        {
            IptvServiceAccountId = series.IptvServiceAccountId,
            SeriesItemId = series.Id,
            SeasonNumber = seasonNumber,
            EpisodeNumber = episode.EpisodeNum
        };

        var safePositionSeconds = Math.Max(0, positionSeconds);
        var safeDurationSeconds = GetSafeDurationSeconds(durationSeconds, progress.DurationSeconds, episode.Info?.DurationSeconds);
        var completed = finished || IsWithinCompletionWindow(safePositionSeconds, safeDurationSeconds);

        progress.SeriesId = series.SeriesId;
        progress.EpisodeId = episode.EpisodeId;
        progress.EpisodeTitle = episode.Title;
        progress.DurationSeconds = safeDurationSeconds;
        progress.LastWatchedAtUtc = DateTime.UtcNow;

        if (completed)
        {
            progress.IsViewed = true;
            progress.ResumePositionSeconds = 0;
        }
        else if (safePositionSeconds >= VodMovieProgressService.ResumeStartThresholdSeconds)
        {
            progress.IsViewed = false;
            progress.ResumePositionSeconds = safePositionSeconds;
        }
        else
        {
            progress.IsViewed = false;
            progress.ResumePositionSeconds = 0;
        }

        if (isNew)
        {
            await _progressRepo.AddAsync(progress, cancellationToken);
        }
        else
        {
            await _progressRepo.ReplaceAsync(progress, cancellationToken);
        }

        await SyncSeriesViewedStateAsync(series, seriesInfo, cancellationToken);
        await RefreshContinueWatchingCountAsync(series.IptvServiceAccountId, cancellationToken);
    }

    public async Task SetEpisodeViewedAsync(
        SeriesItem series,
        SeriesInfo seriesInfo,
        int seasonNumber,
        EpisodeStream episode,
        bool isViewed,
        CancellationToken cancellationToken = default)
    {
        if (series.Id <= 0 || series.IptvServiceAccountId <= 0 || seasonNumber <= 0 || episode.EpisodeNum <= 0)
        {
            return;
        }

        var progress = await GetEpisodeProgressAsync(
            series.IptvServiceAccountId,
            series.Id,
            seasonNumber,
            episode.EpisodeNum,
            cancellationToken);
        var isNew = progress is null;
        progress ??= new SeriesEpisodeProgress
        {
            IptvServiceAccountId = series.IptvServiceAccountId,
            SeriesItemId = series.Id,
            SeasonNumber = seasonNumber,
            EpisodeNumber = episode.EpisodeNum
        };

        progress.SeriesId = series.SeriesId;
        progress.EpisodeId = episode.EpisodeId;
        progress.EpisodeTitle = episode.Title;
        progress.DurationSeconds = GetSafeDurationSeconds(progress.DurationSeconds, episode.Info?.DurationSeconds);
        progress.IsViewed = isViewed;
        progress.ResumePositionSeconds = 0;
        progress.LastWatchedAtUtc = isViewed ? DateTime.UtcNow : progress.LastWatchedAtUtc;

        if (isNew)
        {
            await _progressRepo.AddAsync(progress, cancellationToken);
        }
        else
        {
            await _progressRepo.ReplaceAsync(progress, cancellationToken);
        }

        await SyncSeriesViewedStateAsync(series, seriesInfo, cancellationToken);
        await RefreshContinueWatchingCountAsync(series.IptvServiceAccountId, cancellationToken);
    }

    public async Task SetSeriesViewedAsync(
        SeriesItem series,
        SeriesInfo seriesInfo,
        bool isViewed,
        CancellationToken cancellationToken = default)
    {
        if (series.Id <= 0 || series.IptvServiceAccountId <= 0)
        {
            return;
        }

        foreach (var (seasonNumber, episode) in GetAllEpisodes(seriesInfo))
        {
            await SetEpisodeViewedCoreAsync(series, seasonNumber, episode, isViewed, cancellationToken);
        }

        var persistedSeries = await _seriesRepo.GetByIdAsync(series.Id, cancellationToken);
        if (persistedSeries is not null && persistedSeries.IptvServiceAccountId == series.IptvServiceAccountId)
        {
            persistedSeries.IsViewed = isViewed;
            await _seriesRepo.ReplaceAsync(persistedSeries, cancellationToken);
            series.IsViewed = isViewed;
        }

        await RefreshContinueWatchingCountAsync(series.IptvServiceAccountId, cancellationToken);
    }

    public async Task RefreshContinueWatchingCountAsync(
        int serviceId,
        CancellationToken cancellationToken = default)
    {
        if (serviceId <= 0)
        {
            return;
        }

        var progressQuery = _progressRepo.StreamAllAsync()
            .Where(progress => progress.IptvServiceAccountId == serviceId
                && (progress.IsViewed || (!progress.IsViewed
                    && progress.ResumePositionSeconds >= VodMovieProgressService.ResumeStartThresholdSeconds)));
        var count = await _seriesRepo.StreamAllAsync()
            .CountAsync(series => series.IptvServiceAccountId == serviceId
                && !series.IsViewed
                && progressQuery.Any(progress => progress.SeriesItemId == series.Id),
                cancellationToken);
        await UpsertContinueWatchingCountAsync(serviceId, count, cancellationToken);
    }

    public async Task<int> ClearContinueWatchingAsync(
        int serviceId,
        CancellationToken cancellationToken = default)
    {
        if (serviceId <= 0)
        {
            return 0;
        }

        var continueWatchingSeriesIds = await GetContinueWatchingSeriesQuery(serviceId)
            .Select(series => series.Id)
            .ToListAsync(cancellationToken);
        if (continueWatchingSeriesIds.Count == 0)
        {
            await UpsertContinueWatchingCountAsync(serviceId, 0, cancellationToken);
            return 0;
        }

        var progressItems = await _progressRepo.StreamAllAsync()
            .Where(progress => progress.IptvServiceAccountId == serviceId
                && continueWatchingSeriesIds.Contains(progress.SeriesItemId))
            .ToListAsync(cancellationToken);
        foreach (var progress in progressItems)
        {
            progress.IsViewed = false;
            progress.ResumePositionSeconds = 0;
            progress.LastWatchedAtUtc = null;
            await _progressRepo.ReplaceAsync(progress, cancellationToken);
        }

        var seriesItems = await _seriesRepo.StreamAllAsync()
            .Where(series => series.IptvServiceAccountId == serviceId
                && continueWatchingSeriesIds.Contains(series.Id)
                && series.IsViewed)
            .ToListAsync(cancellationToken);
        foreach (var series in seriesItems)
        {
            series.IsViewed = false;
            await _seriesRepo.ReplaceAsync(series, cancellationToken);
        }

        await UpsertContinueWatchingCountAsync(serviceId, 0, cancellationToken);
        return continueWatchingSeriesIds.Count;
    }

    public async Task SyncSeriesViewedStateAsync(
        SeriesItem series,
        SeriesInfo seriesInfo,
        CancellationToken cancellationToken = default)
    {
        if (series.Id <= 0 || series.IptvServiceAccountId <= 0)
        {
            return;
        }

        var progressItems = await GetForSeriesAsync(series.IptvServiceAccountId, series.Id, cancellationToken);
        var viewed = IsSeriesViewed(seriesInfo, progressItems);
        if (series.IsViewed == viewed)
        {
            return;
        }

        var persistedSeries = await _seriesRepo.GetByIdAsync(series.Id, cancellationToken);
        if (persistedSeries is null || persistedSeries.IptvServiceAccountId != series.IptvServiceAccountId)
        {
            return;
        }

        persistedSeries.IsViewed = viewed;
        await _seriesRepo.ReplaceAsync(persistedSeries, cancellationToken);
        series.IsViewed = viewed;
    }

    public bool IsSeriesViewed(SeriesInfo seriesInfo, IEnumerable<SeriesEpisodeProgress> progressItems)
    {
        var allEpisodes = GetAllEpisodes(seriesInfo).ToList();
        if (allEpisodes.Count == 0)
        {
            return false;
        }

        var progressByEpisode = progressItems.ToDictionary(
            progress => GetKey(progress.SeasonNumber, progress.EpisodeNumber),
            progress => progress);

        return allEpisodes.All(episode =>
            progressByEpisode.TryGetValue(GetKey(episode.SeasonNumber, episode.Episode.EpisodeNum), out var progress)
            && progress.IsViewed);
    }

    private static IEnumerable<(int SeasonNumber, EpisodeStream Episode)> GetAllEpisodes(SeriesInfo seriesInfo)
    {
        foreach (var season in seriesInfo.Episodes)
        {
            var seasonNumber = ParseSeasonNumber(season.Key);
            if (seasonNumber <= 0)
            {
                continue;
            }

            foreach (var episode in season.Value.Where(episode => episode.EpisodeNum > 0))
            {
                yield return (seasonNumber, episode);
            }
        }
    }

    private static (int SeasonNumber, EpisodeStream Episode)? GetNextUnviewedEpisode(
        SeriesInfo seriesInfo,
        IEnumerable<SeriesEpisodeProgress> progressItems,
        int afterSeasonNumber,
        int afterEpisodeNumber)
    {
        var progressByEpisode = progressItems.ToDictionary(
            progress => GetKey(progress.SeasonNumber, progress.EpisodeNumber),
            progress => progress);

        foreach (var episode in GetAllEpisodes(seriesInfo)
            .OrderBy(episode => episode.SeasonNumber)
            .ThenBy(episode => episode.Episode.EpisodeNum)
            .Where(episode => episode.SeasonNumber > afterSeasonNumber
                || (episode.SeasonNumber == afterSeasonNumber && episode.Episode.EpisodeNum > afterEpisodeNumber)))
        {
            if (!progressByEpisode.TryGetValue(GetKey(episode.SeasonNumber, episode.Episode.EpisodeNum), out var progress)
                || !progress.IsViewed)
            {
                return episode;
            }
        }

        return null;
    }

    public static string GetKey(int seasonNumber, int episodeNumber) =>
        $"{seasonNumber}:{episodeNumber}";

    private static int ParseSeasonNumber(string value) =>
        int.TryParse(value, out var parsed) ? parsed : 0;

    private static double? GetSafeDurationSeconds(params double?[] values) =>
        values.FirstOrDefault(value => value is > 0);

    private async Task SetEpisodeViewedCoreAsync(
        SeriesItem series,
        int seasonNumber,
        EpisodeStream episode,
        bool isViewed,
        CancellationToken cancellationToken)
    {
        var progress = await GetEpisodeProgressAsync(
            series.IptvServiceAccountId,
            series.Id,
            seasonNumber,
            episode.EpisodeNum,
            cancellationToken);
        var isNew = progress is null;
        progress ??= new SeriesEpisodeProgress
        {
            IptvServiceAccountId = series.IptvServiceAccountId,
            SeriesItemId = series.Id,
            SeasonNumber = seasonNumber,
            EpisodeNumber = episode.EpisodeNum
        };

        progress.SeriesId = series.SeriesId;
        progress.EpisodeId = episode.EpisodeId;
        progress.EpisodeTitle = episode.Title;
        progress.DurationSeconds = GetSafeDurationSeconds(progress.DurationSeconds, episode.Info?.DurationSeconds);
        progress.IsViewed = isViewed;
        progress.ResumePositionSeconds = 0;
        progress.LastWatchedAtUtc = isViewed ? DateTime.UtcNow : progress.LastWatchedAtUtc;

        if (isNew)
        {
            await _progressRepo.AddAsync(progress, cancellationToken);
        }
        else
        {
            await _progressRepo.ReplaceAsync(progress, cancellationToken);
        }
    }

    private async Task UpsertContinueWatchingCountAsync(
        int serviceId,
        int streamCount,
        CancellationToken cancellationToken)
    {
        var categoryId = SeriesCategory.DefaultSeriesCategory.ContinueWatching.ToString();
        var category = await _seriesCategoriesRepo.StreamAllAsync()
            .FirstOrDefaultAsync(
                entry => entry.IptvServiceAccountId == serviceId && entry.CategoryId == categoryId,
                cancellationToken);

        if (category is null)
        {
            category = new SeriesCategory
            {
                IptvServiceAccountId = serviceId,
                CategoryId = categoryId,
                CategoryName = "Continue Watching",
                StreamCount = streamCount
            };
            await _seriesCategoriesRepo.AddAsync(category, cancellationToken);
            return;
        }

        category.StreamCount = streamCount;
        await _seriesCategoriesRepo.ReplaceAsync(category, cancellationToken);
    }

    private IQueryable<SeriesItem> GetContinueWatchingSeriesQuery(int serviceId)
    {
        var progressQuery = _progressRepo.StreamAllAsync()
            .Where(progress => progress.IptvServiceAccountId == serviceId
                && (progress.IsViewed || (!progress.IsViewed
                    && progress.ResumePositionSeconds >= VodMovieProgressService.ResumeStartThresholdSeconds)));

        return _seriesRepo.StreamAllAsync()
            .Where(series => series.IptvServiceAccountId == serviceId
                && !series.IsViewed
                && progressQuery.Any(progress => progress.SeriesItemId == series.Id));
    }

    private static bool IsWithinCompletionWindow(double positionSeconds, double? durationSeconds) =>
        durationSeconds is > 0
        && positionSeconds > 0
        && durationSeconds.Value - positionSeconds <= VodMovieProgressService.CompletionWindowSeconds;
}

public sealed record SeriesContinueTarget(
    int SeasonNumber,
    int EpisodeNumber,
    bool IsResume,
    SeriesEpisodeProgress? Progress);
