// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Net;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WinIPTV.Domain;

namespace WinIPTV.Services;

public enum XtreamPlaylistExportKind
{
    Live,
    Movies,
    SeriesEpisodes
}

public sealed record XtreamPlaylistExportResult(
    string FilePath,
    int ItemCount,
    int FailedSeriesCount = 0);

public sealed record SeriesEpisodeCatalogProgress(
    int CompletedSeriesCount,
    int TotalSeriesCount,
    int EpisodeCount,
    int FailedSeriesCount);

public interface IXtreamPlaylistExportService
{
    Task<IOperationResult<XtreamPlaylistExportResult>> ExportAsync(
        IptvServiceAccount account,
        XtreamPlaylistExportKind kind,
        string filePath,
        CancellationToken cancellationToken = default);

    Task<IOperationResult<SeriesEpisodeCatalogProgress>> RefreshSeriesEpisodeCatalogAsync(
        IptvServiceAccount account,
        IProgress<SeriesEpisodeCatalogProgress>? progress = null,
        CancellationToken cancellationToken = default);
}

public sealed class XtreamPlaylistExportService : IXtreamPlaylistExportService, IDisposable
{
    private const string UsernamePlaceholder = "{username}";
    private const string PasswordPlaceholder = "{password}";
    private const string DefaultEpisodeExtension = "mp4";
    private const int SeriesCatalogMaxConcurrency = 8;

    private static readonly JsonSerializerOptions XtreamJsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private readonly AppDbContext _db;
    private readonly AppSettings _appSettings;
    private readonly ILogger<XtreamPlaylistExportService> _logger;
    private readonly HttpClient _httpClient;

    public XtreamPlaylistExportService(
        AppDbContext db,
        AppSettings appSettings,
        ILogger<XtreamPlaylistExportService> logger)
    {
        _db = db;
        _appSettings = appSettings;
        _logger = logger;
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    public async Task<IOperationResult<XtreamPlaylistExportResult>> ExportAsync(
        IptvServiceAccount account,
        XtreamPlaylistExportKind kind,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (account.ServiceType != IptvServiceType.Xtream)
        {
            return new ErrorResult<XtreamPlaylistExportResult>(
                "Playlist export is only available for Xtream services");
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return new ErrorResult<XtreamPlaylistExportResult>("Export file path is empty");
        }

        try
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var tempFilePath = Path.Combine(
                Path.GetDirectoryName(filePath)!,
                $".{Path.GetFileName(filePath)}.{Guid.NewGuid():N}.tmp");

            IOperationResult<XtreamPlaylistExportResult> result;
            try
            {
                result = kind switch
                {
                    XtreamPlaylistExportKind.Live => await ExportLiveAsync(account, tempFilePath, filePath, cancellationToken),
                    XtreamPlaylistExportKind.Movies => await ExportMoviesAsync(account, tempFilePath, filePath, cancellationToken),
                    XtreamPlaylistExportKind.SeriesEpisodes => await ExportSeriesEpisodesAsync(account, tempFilePath, filePath, cancellationToken),
                    _ => new ErrorResult<XtreamPlaylistExportResult>("Unknown export type")
                };
            }
            finally
            {
                TryDeleteFile(tempFilePath);
            }

            return result;
        }
        catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            return new FailureResult<XtreamPlaylistExportResult>("Playlist export was cancelled", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Xtream playlist export failed for {Kind}", kind);
            return new FailureResult<XtreamPlaylistExportResult>(ex);
        }
    }

    public void Dispose() => _httpClient.Dispose();

    private async Task<IOperationResult<XtreamPlaylistExportResult>> ExportLiveAsync(
        IptvServiceAccount account,
        string tempFilePath,
        string filePath,
        CancellationToken cancellationToken)
    {
        var streams = await _db.LiveStreams
            .AsNoTracking()
            .Where(stream => stream.IptvServiceAccountId == account.Id)
            .OrderBy(stream => stream.Name)
            .ToListAsync(cancellationToken);

        if (streams.Count == 0)
        {
            return new ErrorResult<XtreamPlaylistExportResult>("No live stream data found for this service");
        }

        var categoryNames = await _db.LiveCategories
            .AsNoTracking()
            .Where(category => category.IptvServiceAccountId == account.Id)
            .ToDictionaryAsync(category => category.CategoryId, category => category.CategoryName, cancellationToken);

        await using (var writer = CreateWriter(tempFilePath))
        {
            await writer.WriteLineAsync("#EXTM3U");

            foreach (var stream in streams)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var groupTitle = GetCategoryName(categoryNames, stream.CategoryId);
                var url = BuildPlaylistUrl(account, "GetLiveStreamUrlAsync", stream.sid, FirstNonEmpty(stream.stype, GetLiveExtension()));

                await WriteEntryAsync(
                    writer,
                    stream.Name,
                    url,
                    stream.StreamIcon,
                    groupTitle,
                    stream.EpgChannelId,
                    stream.TvgName);
            }
        }

        PublishExportFile(tempFilePath, filePath);
        return new SuccessResult<XtreamPlaylistExportResult>(
            new XtreamPlaylistExportResult(filePath, streams.Count));
    }

    private async Task<IOperationResult<XtreamPlaylistExportResult>> ExportMoviesAsync(
        IptvServiceAccount account,
        string tempFilePath,
        string filePath,
        CancellationToken cancellationToken)
    {
        var streams = await _db.VodStreams
            .AsNoTracking()
            .Where(stream => stream.IptvServiceAccountId == account.Id)
            .OrderBy(stream => stream.Name)
            .ToListAsync(cancellationToken);

        if (streams.Count == 0)
        {
            return new ErrorResult<XtreamPlaylistExportResult>("No movie stream data found for this service");
        }

        var categoryNames = await _db.VodCategories
            .AsNoTracking()
            .Where(category => category.IptvServiceAccountId == account.Id)
            .ToDictionaryAsync(category => category.CategoryId, category => category.CategoryName, cancellationToken);

        await using (var writer = CreateWriter(tempFilePath))
        {
            await writer.WriteLineAsync("#EXTM3U");

            foreach (var stream in streams)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var url = BuildPlaylistUrl(account, "GetVodStreamUrlAsync", stream.sid, stream.stype);

                await WriteEntryAsync(
                    writer,
                    stream.Name,
                    url,
                    stream.StreamIcon,
                    GetCategoryName(categoryNames, stream.CategoryId),
                    tvgId: null,
                    tvgName: stream.Name);
            }
        }

        PublishExportFile(tempFilePath, filePath);
        return new SuccessResult<XtreamPlaylistExportResult>(
            new XtreamPlaylistExportResult(filePath, streams.Count));
    }

    private async Task<IOperationResult<XtreamPlaylistExportResult>> ExportSeriesEpisodesAsync(
        IptvServiceAccount account,
        string tempFilePath,
        string filePath,
        CancellationToken cancellationToken)
    {
        var episodes = await _db.SeriesEpisodes
            .AsNoTracking()
            .Where(episode => episode.IptvServiceAccountId == account.Id
                && !string.IsNullOrWhiteSpace(episode.EpisodeId))
            .OrderBy(episode => episode.SeriesId)
            .ThenBy(episode => episode.SeasonNumber)
            .ThenBy(episode => episode.EpisodeNumber)
            .ToListAsync(cancellationToken);

        if (episodes.Count == 0)
        {
            return new ErrorResult<XtreamPlaylistExportResult>(
                "No series episode catalog data found for this service. Run Update Episodes first.");
        }

        var seriesItems = await _db.SeriesItems
            .AsNoTracking()
            .Where(series => series.IptvServiceAccountId == account.Id)
            .ToListAsync(cancellationToken);
        var seriesByItemId = seriesItems
            .Where(series => series.Id > 0)
            .ToDictionary(series => series.Id);
        var seriesBySeriesId = seriesItems
            .GroupBy(series => series.SeriesId)
            .ToDictionary(group => group.Key, group => group.First());

        var categoryNames = await _db.SeriesCategories
            .AsNoTracking()
            .Where(category => category.IptvServiceAccountId == account.Id)
            .ToDictionaryAsync(category => category.CategoryId, category => category.CategoryName, cancellationToken);

        await using (var writer = CreateWriter(tempFilePath))
        {
            await writer.WriteLineAsync("#EXTM3U");
            foreach (var episode in episodes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var series = ResolveSeries(episode, seriesByItemId, seriesBySeriesId);
                var seriesName = FirstNonEmpty(series?.Name, $"Series {episode.SeriesId}")!;
                var episodeTitle = FirstNonEmpty(episode.Title, $"Episode {episode.EpisodeNumber}")!;
                var displayName = $"{seriesName} - S{episode.SeasonNumber:00}E{episode.EpisodeNumber:00} - {episodeTitle}";
                var url = BuildPlaylistUrl(
                    account,
                    "GetEpisodeStreamUrlAsync",
                    episode.EpisodeId,
                    FirstNonEmpty(episode.ContainerExtension, GetExtensionFromEpisodeId(episode.EpisodeId), DefaultEpisodeExtension));

                await WriteEntryAsync(
                    writer,
                    displayName,
                    url,
                    FirstNonEmpty(episode.PosterUrl, series?.Cover),
                    FirstNonEmpty(series?.Name, GetCategoryName(categoryNames, series?.CategoryId)),
                    tvgId: null,
                    tvgName: displayName);
            }
        }

        PublishExportFile(tempFilePath, filePath);
        return new SuccessResult<XtreamPlaylistExportResult>(
            new XtreamPlaylistExportResult(filePath, episodes.Count));
    }

    public async Task<IOperationResult<SeriesEpisodeCatalogProgress>> RefreshSeriesEpisodeCatalogAsync(
        IptvServiceAccount account,
        IProgress<SeriesEpisodeCatalogProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (account.ServiceType != IptvServiceType.Xtream)
        {
            return new ErrorResult<SeriesEpisodeCatalogProgress>(
                "Series episode catalog is only available for Xtream services");
        }

        var seriesItems = await _db.SeriesItems
            .AsNoTracking()
            .Where(series => series.IptvServiceAccountId == account.Id)
            .OrderBy(series => series.Name)
            .ToListAsync(cancellationToken);

        if (seriesItems.Count == 0)
        {
            return new ErrorResult<SeriesEpisodeCatalogProgress>(
                "No series data found for this service. Update Series first.");
        }

        var episodeBag = new ConcurrentBag<SeriesEpisode>();
        var failedSeriesCount = 0;
        var completedSeriesCount = 0;
        var totalSeriesCount = seriesItems.Count(series => series.Id > 0);
        progress?.Report(new SeriesEpisodeCatalogProgress(0, totalSeriesCount, 0, 0));

        await Parallel.ForEachAsync(
            seriesItems.Where(series => series.Id > 0),
            new ParallelOptions
            {
                CancellationToken = cancellationToken,
                MaxDegreeOfParallelism = SeriesCatalogMaxConcurrency
            },
            async (series, token) =>
            {
                try
                {
                    var loadedEpisodes = await LoadSeriesEpisodesAsync(account, series, token);
                    foreach (var episode in loadedEpisodes)
                    {
                        episodeBag.Add(episode);
                    }
                }
                catch (Exception ex)
                {
                    _ = Interlocked.Increment(ref failedSeriesCount);
                    _logger.LogWarning(
                        ex,
                        "Could not load series episode catalog for {SeriesName} ({SeriesId})",
                        series.Name,
                        series.SeriesId);
                }
                finally
                {
                    var completed = Interlocked.Increment(ref completedSeriesCount);
                    progress?.Report(
                        new SeriesEpisodeCatalogProgress(
                            completed,
                            totalSeriesCount,
                            episodeBag.Count,
                            Volatile.Read(ref failedSeriesCount)));
                }
            });

        var episodes = episodeBag.ToList();
        if (episodes.Count == 0)
        {
            return failedSeriesCount > 0
                ? new ErrorResult<SeriesEpisodeCatalogProgress>(
                    "No series episode catalog data could be loaded; provider requests failed.")
                : new ErrorResult<SeriesEpisodeCatalogProgress>(
                    "No series episode catalog data found for this service.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        await _db.SeriesEpisodes
            .Where(episode => episode.IptvServiceAccountId == account.Id)
            .ExecuteDeleteAsync(cancellationToken);
        await _db.SeriesEpisodes.AddRangeAsync(
            episodes
                .GroupBy(episode => episode.EpisodeId, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First()),
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var finalProgress = new SeriesEpisodeCatalogProgress(
            completedSeriesCount,
            totalSeriesCount,
            episodes.Count,
            failedSeriesCount);
        progress?.Report(finalProgress);

        return new SuccessResult<SeriesEpisodeCatalogProgress>(finalProgress);
    }

    private async Task<List<SeriesEpisode>> LoadSeriesEpisodesAsync(
        IptvServiceAccount account,
        SeriesItem series,
        CancellationToken cancellationToken)
    {
        var url = BuildApiUrl(account, "GetSeriesInfoAsync", series.SeriesId);
        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var seriesInfo = JsonSerializer.Deserialize<SeriesInfo>(json, XtreamJsonOptions);
        if (seriesInfo?.Episodes.Count is null or 0)
        {
            return [];
        }

        var episodes = new List<SeriesEpisode>();
        foreach (var (seasonNumber, episode) in EnumerateEpisodes(seriesInfo))
        {
            if (string.IsNullOrWhiteSpace(episode.EpisodeId))
            {
                continue;
            }

            episodes.Add(
                new SeriesEpisode
                {
                    IptvServiceAccountId = account.Id,
                    SeriesItemId = series.Id,
                    SeriesId = series.SeriesId,
                    SeasonNumber = seasonNumber,
                    EpisodeNumber = episode.EpisodeNum,
                    EpisodeId = episode.EpisodeId,
                    Title = FirstNonEmpty(episode.Title, $"Episode {episode.EpisodeNum}")!,
                    ContainerExtension = FirstNonEmpty(episode.ContainerExtension, DefaultEpisodeExtension)!,
                    PosterUrl = FirstNonEmpty(episode.Info?.PosterUrl, series.Cover, seriesInfo.Details.PosterUrl)
                });
        }

        return episodes;
    }

    private string BuildApiUrl(IptvServiceAccount account, string formatKey, int seriesId)
    {
        var format = GetUrlFormat(formatKey);
        return format
            .Replace("{serverurl}", account.ServiceUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)
            .Replace("{username}", WebUtility.UrlEncode(account.Username), StringComparison.OrdinalIgnoreCase)
            .Replace("{password}", WebUtility.UrlEncode(account.Password), StringComparison.OrdinalIgnoreCase)
            .Replace("{seriesid}", seriesId.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private string BuildPlaylistUrl(
        IptvServiceAccount account,
        string formatKey,
        string streamId,
        string? streamType)
    {
        var format = GetUrlFormat(formatKey);
        return format
            .Replace("{serverurl}", account.ServiceUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)
            .Replace("{username}", UsernamePlaceholder, StringComparison.OrdinalIgnoreCase)
            .Replace("{password}", PasswordPlaceholder, StringComparison.OrdinalIgnoreCase)
            .Replace("{sid}", streamId, StringComparison.OrdinalIgnoreCase)
            .Replace("{stype}", FirstNonEmpty(streamType, "ts"), StringComparison.OrdinalIgnoreCase);
    }

    private string GetUrlFormat(string formatKey)
    {
        var profile = _appSettings.XtreamAPI.Profiles[_appSettings.XtreamAPI.DefaultProfile];
        return profile.UrlFormat[formatKey];
    }

    private string? GetLiveExtension()
    {
        var profile = _appSettings.XtreamAPI.Profiles[_appSettings.XtreamAPI.DefaultProfile];
        return profile.LiveUrlExtension;
    }

    private static SeriesItem? ResolveSeries(
        SeriesEpisode episode,
        IReadOnlyDictionary<int, SeriesItem> seriesByItemId,
        IReadOnlyDictionary<int, SeriesItem> seriesBySeriesId)
    {
        if (seriesByItemId.TryGetValue(episode.SeriesItemId, out var seriesByItem))
        {
            return seriesByItem;
        }

        return seriesBySeriesId.TryGetValue(episode.SeriesId, out var seriesBySeriesIdValue)
            ? seriesBySeriesIdValue
            : null;
    }

    private static string? GetExtensionFromEpisodeId(string episodeId)
    {
        var extension = Path.GetExtension(episodeId);
        return string.IsNullOrWhiteSpace(extension)
            ? null
            : extension.TrimStart('.');
    }

    private static async Task WriteEntryAsync(
        StreamWriter writer,
        string name,
        string url,
        string? logo,
        string? groupTitle,
        string? tvgId,
        string? tvgName)
    {
        var attributes = new List<string>();
        AddAttribute(attributes, "tvg-id", tvgId);
        AddAttribute(attributes, "tvg-name", tvgName);
        AddAttribute(attributes, "tvg-logo", logo);
        AddAttribute(attributes, "group-title", groupTitle);

        var attributeText = attributes.Count > 0
            ? $" {string.Join(' ', attributes)}"
            : string.Empty;
        await writer.WriteLineAsync($"#EXTINF:-1{attributeText},{EscapeDisplayText(name)}");
        await writer.WriteLineAsync(url);
    }

    private static StreamWriter CreateWriter(string filePath) =>
        new(filePath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

    private static void PublishExportFile(string tempFilePath, string filePath)
    {
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        File.Move(tempFilePath, filePath);
    }

    private static void TryDeleteFile(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch
        {
            // Best effort cleanup of failed temporary export files.
        }
    }

    private static IEnumerable<(int SeasonNumber, EpisodeStream Episode)> EnumerateEpisodes(SeriesInfo seriesInfo)
    {
        foreach (var season in seriesInfo.Episodes)
        {
            if (!int.TryParse(season.Key, out var seasonNumber))
            {
                seasonNumber = 0;
            }

            foreach (var episode in season.Value.OrderBy(episode => episode.EpisodeNum))
            {
                yield return (seasonNumber, episode);
            }
        }
    }

    private static string? GetCategoryName(
        IReadOnlyDictionary<string, string> categoryNames,
        string? categoryId) =>
        !string.IsNullOrWhiteSpace(categoryId)
            && categoryNames.TryGetValue(categoryId, out var categoryName)
            ? categoryName
            : null;

    private static void AddAttribute(List<string> attributes, string name, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        attributes.Add($"{name}=\"{EscapeAttribute(value)}\"");
    }

    private static string EscapeAttribute(string value) =>
        value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal)
            .Trim();

    private static string EscapeDisplayText(string value) =>
        value
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal)
            .Trim();

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

}
