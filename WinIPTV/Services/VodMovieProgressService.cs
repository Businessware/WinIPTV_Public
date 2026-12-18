// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.EntityFrameworkCore;
using WinIPTV.Domain;

namespace WinIPTV.Services;

public sealed class VodMovieProgressService
{
    public const double ResumeStartThresholdSeconds = 15;
    public const double CompletionWindowSeconds = 180;

    private readonly ICrudRepository<VodStream> _vodStreamsRepo;
    private readonly ICrudRepository<VodCategory> _vodCategoriesRepo;

    public VodMovieProgressService(
        ICrudRepository<VodStream> vodStreamsRepo,
        ICrudRepository<VodCategory> vodCategoriesRepo)
    {
        _vodStreamsRepo = vodStreamsRepo;
        _vodCategoriesRepo = vodCategoriesRepo;
    }

    public static bool CanResume(VodStream? movie) =>
        movie is { IsViewed: false, ResumePositionSeconds: >= ResumeStartThresholdSeconds };

    public async Task SaveProgressAsync(
        int movieId,
        double positionSeconds,
        double? durationSeconds,
        bool finished,
        CancellationToken cancellationToken = default)
    {
        if (movieId <= 0)
        {
            return;
        }

        var movie = await _vodStreamsRepo.GetByIdAsync(movieId, cancellationToken);
        if (movie is null)
        {
            return;
        }

        var previousContinueWatching = IsContinueWatching(movie);
        var safePositionSeconds = Math.Max(0, positionSeconds);
        var safeDurationSeconds = GetSafeDurationSeconds(durationSeconds, movie.DurationSeconds);
        var completed = finished || IsWithinCompletionWindow(safePositionSeconds, safeDurationSeconds);

        if (safeDurationSeconds is > 0)
        {
            movie.DurationSeconds = safeDurationSeconds.Value;
        }

        if (completed)
        {
            movie.IsViewed = true;
            movie.ResumePositionSeconds = 0;
            movie.LastWatchedAtUtc = DateTime.UtcNow;
        }
        else if (safePositionSeconds >= ResumeStartThresholdSeconds)
        {
            movie.IsViewed = false;
            movie.ResumePositionSeconds = safePositionSeconds;
            movie.LastWatchedAtUtc = DateTime.UtcNow;
        }
        else
        {
            movie.ResumePositionSeconds = 0;
        }

        await _vodStreamsRepo.ReplaceAsync(movie, cancellationToken);
        await UpdateContinueWatchingCountIfNeededAsync(
            movie.IptvServiceAccountId,
            previousContinueWatching,
            IsContinueWatching(movie),
            cancellationToken);
    }

    public async Task<int> ClearContinueWatchingAsync(
        int serviceId,
        CancellationToken cancellationToken = default)
    {
        if (serviceId <= 0)
        {
            return 0;
        }

        var movies = await _vodStreamsRepo.StreamAllAsync()
            .Where(movie => movie.IptvServiceAccountId == serviceId
                && !movie.IsViewed
                && movie.ResumePositionSeconds >= ResumeStartThresholdSeconds)
            .ToListAsync(cancellationToken);

        foreach (var movie in movies)
        {
            movie.ResumePositionSeconds = 0;
            await _vodStreamsRepo.ReplaceAsync(movie, cancellationToken);
        }

        await UpsertContinueWatchingCountAsync(serviceId, 0, cancellationToken);
        return movies.Count;
    }

    public async Task RefreshContinueWatchingCountAsync(
        int serviceId,
        CancellationToken cancellationToken = default)
    {
        if (serviceId <= 0)
        {
            return;
        }

        var count = await _vodStreamsRepo.StreamAllAsync()
            .CountAsync(movie => movie.IptvServiceAccountId == serviceId
                && !movie.IsViewed
                && movie.ResumePositionSeconds >= ResumeStartThresholdSeconds,
                cancellationToken);
        await UpsertContinueWatchingCountAsync(serviceId, count, cancellationToken);
    }

    private async Task UpdateContinueWatchingCountIfNeededAsync(
        int serviceId,
        bool wasContinueWatching,
        bool isContinueWatching,
        CancellationToken cancellationToken)
    {
        if (wasContinueWatching == isContinueWatching)
        {
            return;
        }

        await RefreshContinueWatchingCountAsync(serviceId, cancellationToken);
    }

    private async Task UpsertContinueWatchingCountAsync(
        int serviceId,
        int streamCount,
        CancellationToken cancellationToken)
    {
        var categoryId = VodCategory.DefaultVodCategory.ContinueWatching.ToString();
        var category = await _vodCategoriesRepo.StreamAllAsync()
            .FirstOrDefaultAsync(
                entry => entry.IptvServiceAccountId == serviceId && entry.CategoryId == categoryId,
                cancellationToken);

        if (category is null)
        {
            category = new VodCategory
            {
                IptvServiceAccountId = serviceId,
                CategoryId = categoryId,
                CategoryName = "Continue Watching",
                StreamCount = streamCount
            };
            await _vodCategoriesRepo.AddAsync(category, cancellationToken);
            return;
        }

        category.StreamCount = streamCount;
        await _vodCategoriesRepo.ReplaceAsync(category, cancellationToken);
    }

    private static bool IsContinueWatching(VodStream movie) =>
        CanResume(movie);

    private static double? GetSafeDurationSeconds(double? incomingDurationSeconds, double? existingDurationSeconds)
    {
        if (incomingDurationSeconds is > 0)
        {
            return incomingDurationSeconds.Value;
        }

        return existingDurationSeconds is > 0 ? existingDurationSeconds.Value : null;
    }

    private static bool IsWithinCompletionWindow(double positionSeconds, double? durationSeconds) =>
        durationSeconds is > 0
        && positionSeconds > 0
        && durationSeconds.Value - positionSeconds <= CompletionWindowSeconds;
}
