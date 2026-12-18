// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public sealed class EpgCacheService : IEpgCacheService, IAsyncDisposable
    {
        private static readonly bool XmlTvBackgroundRefreshEnabled = false;
        private static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(6);
        private static readonly TimeSpan FailedRefreshInterval = TimeSpan.FromHours(2);
        private const int BatchSize = 500;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly LiveProviderServiceFactory _liveProviderFactory;
        private readonly AppState _appState;
        private readonly ILogger<EpgCacheService> _logger;
        private readonly SemaphoreSlim _refreshGate = new(1, 1);

        private CancellationTokenSource? _backgroundCts;
        private Task? _backgroundTask;
        private bool _disposed;

        public event Action? EpgCacheUpdated;

        public EpgCacheService(
            IServiceScopeFactory scopeFactory,
            LiveProviderServiceFactory liveProviderFactory,
            AppState appState,
            ILogger<EpgCacheService> logger)
        {
            _scopeFactory = scopeFactory;
            _liveProviderFactory = liveProviderFactory;
            _appState = appState;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            if (!XmlTvBackgroundRefreshEnabled)
            {
                _logger.LogInformation("XMLTV EPG background refresh is disabled");
                return Task.CompletedTask;
            }

            if (_disposed || _backgroundTask is { IsCompleted: false })
            {
                return Task.CompletedTask;
            }

            _backgroundCts?.Dispose();
            _backgroundCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _backgroundTask = RunBackgroundRefreshAsync(_backgroundCts.Token);

            return Task.CompletedTask;
        }

        public async Task StopAsync()
        {
            if (_backgroundCts is null)
            {
                return;
            }

            try
            {
                await _backgroundCts.CancelAsync();
                if (_backgroundTask is not null)
                {
                    await _backgroundTask;
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _backgroundCts.Dispose();
                _backgroundCts = null;
                _backgroundTask = null;
            }
        }

        public async Task<IOperationResult> RefreshAsync(CancellationToken cancellationToken = default)
        {
            if (!await _refreshGate.WaitAsync(0, cancellationToken))
            {
                return new ErrorResult("XMLTV refresh is already running");
            }

            try
            {
                _logger.LogInformation("Starting XMLTV EPG cache refresh");
                var currentService = _appState.CurrentService;
                if (currentService is null)
                {
                    return new ErrorResult("No active IPTV service selected");
                }

                var provider = _liveProviderFactory.GetProvider(currentService);
                var result = await provider.GetXmlTvAsync(ImportXmlTvAsync, cancellationToken);

                if (result.Success)
                {
                    _logger.LogInformation("XMLTV EPG cache refresh completed");
                    EpgCacheUpdated?.Invoke();
                }
                else
                {
                    _logger.LogWarning(
                        result.Exception,
                        "XMLTV EPG cache refresh failed: {Message}",
                        result.ResultMessage);
                }

                return result;
            }
            finally
            {
                _refreshGate.Release();
            }
        }

        public async Task<IOperationResult> CacheShortEpgAsync(
            LiveStream liveStream,
            IEnumerable<ShortEpg>? listings,
            CancellationToken cancellationToken = default)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var serviceId = _appState.CurrentService?.Id ?? 0;
                if (serviceId == 0)
                {
                    return new ErrorResult("No active IPTV service selected");
                }

                var channelId = GetCacheChannelId(liveStream);
                var importedAtUtc = DateTime.UtcNow;
                var programs = BuildShortEpgPrograms(
                    liveStream,
                    serviceId,
                    channelId,
                    listings,
                    importedAtUtc);

                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

                await db.EpgPrograms
                    .Where(program =>
                        program.StreamId == liveStream.StreamId
                        || program.ChannelId == channelId)
                    .Where(program => program.IptvServiceAccountId == serviceId)
                    .ExecuteDeleteAsync(cancellationToken);

                var channel = await db.EpgChannels
                    .SingleOrDefaultAsync(
                        entry =>
                            entry.IptvServiceAccountId == serviceId
                            && entry.ChannelId == channelId,
                        cancellationToken);

                if (channel is null)
                {
                    db.EpgChannels.Add(new EpgChannel
                    {
                        IptvServiceAccountId = serviceId,
                        ChannelId = channelId,
                        DisplayName = liveStream.Name,
                        ImportedAtUtc = importedAtUtc
                    });
                }
                else
                {
                    channel.DisplayName = liveStream.Name;
                    channel.ImportedAtUtc = importedAtUtc;
                }

                db.EpgPrograms.AddRange(programs);
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                _logger.LogDebug(
                    "Cached {ProgramCount} short EPG programmes for stream {StreamId}",
                    programs.Count,
                    liveStream.StreamId);

                EpgCacheUpdated?.Invoke();
                return new SuccessResult();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to cache short EPG programmes for stream {StreamId}",
                    liveStream.StreamId);
                return new FailureResult(ex);
            }
        }

        public async Task<List<EpgProgram>> GetProgramsAsync(
            LiveStream liveStream,
            DateTime fromUtc,
            DateTime toUtc,
            CancellationToken cancellationToken = default)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var serviceId = _appState.CurrentService?.Id ?? 0;
            if (serviceId == 0)
            {
                return [];
            }

            var epgChannelId = GetCacheChannelId(liveStream);
            var streamId = liveStream.StreamId;

            return await db.EpgPrograms
                .AsNoTracking()
                .Where(program =>
                    program.IptvServiceAccountId == serviceId
                    &&
                    program.EndUtc > fromUtc
                    && program.StartUtc < toUtc
                    && (program.StreamId == streamId
                        || program.ChannelId == epgChannelId))
                .OrderBy(program => program.StartUtc)
                .ToListAsync(cancellationToken);
        }

        public async Task<EpgProgram?> GetCurrentProgramAsync(
            LiveStream liveStream,
            CancellationToken cancellationToken = default)
        {
            var nowUtc = DateTime.UtcNow;
            return (await GetProgramsAsync(
                    liveStream,
                    nowUtc.AddMinutes(-1),
                    nowUtc.AddMinutes(1),
                    cancellationToken))
                .FirstOrDefault(program => program.StartUtc <= nowUtc && program.EndUtc > nowUtc);
        }

        private async Task RunBackgroundRefreshAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    var result = await RefreshAsync(cancellationToken);

                    if (!result.Success)
                    {
                        await Task.Delay(FailedRefreshInterval, cancellationToken);
                        continue;
                    }

                    await Task.Delay(RefreshInterval, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task ImportXmlTvAsync(Stream xmlStream, CancellationToken cancellationToken)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var serviceId = _appState.CurrentService?.Id ?? 0;
            if (serviceId == 0)
            {
                return;
            }

            var streamIdsByChannelId = await GetStreamIdsByChannelIdAsync(db, serviceId, cancellationToken);
            var importedAtUtc = DateTime.UtcNow;

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.EpgPrograms
                .Where(program => program.IptvServiceAccountId == serviceId)
                .ExecuteDeleteAsync(cancellationToken);
            await db.EpgChannels
                .Where(channel => channel.IptvServiceAccountId == serviceId)
                .ExecuteDeleteAsync(cancellationToken);

            var channels = new List<EpgChannel>(BatchSize);
            var programs = new List<EpgProgram>(BatchSize);
            var seenChannelIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var channelCount = 0;
            var programCount = 0;

            var settings = new XmlReaderSettings
            {
                Async = true,
                DtdProcessing = DtdProcessing.Ignore,
                IgnoreComments = true,
                IgnoreWhitespace = true
            };

            using var reader = XmlReader.Create(xmlStream, settings);
            while (!reader.EOF)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (reader.NodeType != XmlNodeType.Element)
                {
                    if (!await reader.ReadAsync())
                    {
                        break;
                    }

                    continue;
                }

                if (string.Equals(reader.LocalName, "channel", StringComparison.OrdinalIgnoreCase))
                {
                    var channel = await ReadChannelAsync(reader, serviceId, importedAtUtc, cancellationToken);
                    if (channel is null)
                    {
                        continue;
                    }

                    if (!seenChannelIds.Add(channel.ChannelId))
                    {
                        continue;
                    }

                    channels.Add(channel);
                    channelCount++;
                    if (channels.Count >= BatchSize)
                    {
                        await SaveBatchAsync(db, channels, cancellationToken);
                    }

                    continue;
                }

                if (string.Equals(reader.LocalName, "programme", StringComparison.OrdinalIgnoreCase))
                {
                    var program = await ReadProgramAsync(
                        reader,
                        serviceId,
                        streamIdsByChannelId,
                        importedAtUtc,
                        cancellationToken);
                    if (program is null)
                    {
                        continue;
                    }

                    programs.Add(program);
                    programCount++;
                    if (programs.Count >= BatchSize)
                    {
                        await SaveBatchAsync(db, programs, cancellationToken);
                    }

                    continue;
                }

                if (!await reader.ReadAsync())
                {
                    break;
                }
            }

            await SaveBatchAsync(db, channels, cancellationToken);
            await SaveBatchAsync(db, programs, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Imported {ChannelCount} XMLTV channels and {ProgramCount} programmes",
                channelCount,
                programCount);
        }

        private static List<EpgProgram> BuildShortEpgPrograms(
            LiveStream liveStream,
            int serviceId,
            string channelId,
            IEnumerable<ShortEpg>? listings,
            DateTime importedAtUtc)
        {
            return listings?
                .Select(entry => ToEpgProgram(liveStream, serviceId, channelId, entry, importedAtUtc))
                .OfType<EpgProgram>()
                .OrderBy(program => program.StartUtc)
                .ToList()
                ?? [];
        }

        private static EpgProgram? ToEpgProgram(
            LiveStream liveStream,
            int serviceId,
            string channelId,
            ShortEpg entry,
            DateTime importedAtUtc)
        {
            if (!TryParseProviderTime(entry.StartTimestampRaw, entry.StartRaw, out var startUtc)
                || !TryParseProviderTime(entry.StopTimestampRaw, entry.EndRaw, out var endUtc)
                || endUtc <= startUtc)
            {
                return null;
            }

            return new EpgProgram
            {
                IptvServiceAccountId = serviceId,
                ChannelId = channelId,
                StreamId = liveStream.StreamId,
                StartUtc = startUtc,
                EndUtc = endUtc,
                Title = DecodeProviderText(entry.Title, "Untitled program"),
                Description = DecodeProviderText(entry.Description, "No description available."),
                ImportedAtUtc = importedAtUtc
            };
        }

        private static string GetCacheChannelId(LiveStream liveStream)
        {
            return !string.IsNullOrWhiteSpace(liveStream.EpgChannelId)
                ? liveStream.EpgChannelId.Trim()
                : liveStream.StreamId.ToString(CultureInfo.InvariantCulture);
        }

        private static bool TryParseProviderTime(string? first, string? second, out DateTime utc)
        {
            foreach (var rawValue in new[] { first, second })
            {
                if (string.IsNullOrWhiteSpace(rawValue))
                {
                    continue;
                }

                var value = rawValue.Trim();
                if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var unixValue))
                {
                    utc = value.Length > 10
                        ? DateTimeOffset.FromUnixTimeMilliseconds(unixValue).UtcDateTime
                        : DateTimeOffset.FromUnixTimeSeconds(unixValue).UtcDateTime;

                    return true;
                }

                if (DateTimeOffset.TryParse(
                    value,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var dateTimeOffset))
                {
                    utc = dateTimeOffset.UtcDateTime;
                    return true;
                }
            }

            utc = default;
            return false;
        }

        private static string DecodeProviderText(string? value, string fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            var trimmed = value.Trim();
            var decoded = TryDecodeBase64(trimmed);
            return string.IsNullOrWhiteSpace(decoded) ? trimmed : decoded;
        }

        private static string? TryDecodeBase64(string value)
        {
            if (value.Length < 4 || value.Length % 4 != 0)
            {
                return null;
            }

            try
            {
                var bytes = Convert.FromBase64String(value);
                var decoded = Encoding.UTF8.GetString(bytes).Trim();
                return decoded.Any(char.IsLetterOrDigit) && !decoded.Any(IsInvalidDecodedChar)
                    ? decoded
                    : null;
            }
            catch (FormatException)
            {
                return null;
            }
            catch (DecoderFallbackException)
            {
                return null;
            }
        }

        private static bool IsInvalidDecodedChar(char value)
        {
            return char.IsControl(value) && value is not '\r' and not '\n' and not '\t';
        }

        private static async Task<Dictionary<string, long>> GetStreamIdsByChannelIdAsync(
            AppDbContext db,
            int serviceId,
            CancellationToken cancellationToken)
        {
            var streams = await db.LiveStreams
                .AsNoTracking()
                .Where(stream => stream.IptvServiceAccountId == serviceId)
                .Select(stream => new
                {
                    stream.StreamId,
                    stream.EpgChannelId
                })
                .ToListAsync(cancellationToken);

            var streamIdsByChannelId = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

            foreach (var stream in streams)
            {
                streamIdsByChannelId.TryAdd(stream.StreamId.ToString(CultureInfo.InvariantCulture), stream.StreamId);

                if (!string.IsNullOrWhiteSpace(stream.EpgChannelId))
                {
                    streamIdsByChannelId.TryAdd(stream.EpgChannelId, stream.StreamId);
                }
            }

            return streamIdsByChannelId;
        }

        private static async Task<EpgChannel?> ReadChannelAsync(
            XmlReader reader,
            int serviceId,
            DateTime importedAtUtc,
            CancellationToken cancellationToken)
        {
            var element = await ReadCurrentElementAsync(reader, cancellationToken);
            var channelId = element.Attribute("id")?.Value;
            if (string.IsNullOrWhiteSpace(channelId))
            {
                return null;
            }

            var displayName = element
                .Elements()
                .FirstOrDefault(child => child.Name.LocalName.Equals(
                    "display-name",
                    StringComparison.OrdinalIgnoreCase))
                ?.Value
                .Trim();

            return new EpgChannel
            {
                IptvServiceAccountId = serviceId,
                ChannelId = channelId.Trim(),
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName,
                ImportedAtUtc = importedAtUtc
            };
        }

        private static async Task<EpgProgram?> ReadProgramAsync(
            XmlReader reader,
            int serviceId,
            IReadOnlyDictionary<string, long> streamIdsByChannelId,
            DateTime importedAtUtc,
            CancellationToken cancellationToken)
        {
            var element = await ReadCurrentElementAsync(reader, cancellationToken);
            var channelId = element.Attribute("channel")?.Value?.Trim();
            var startRaw = element.Attribute("start")?.Value;
            var stopRaw = element.Attribute("stop")?.Value;

            if (string.IsNullOrWhiteSpace(channelId)
                || !TryParseXmlTvTime(startRaw, out var startUtc)
                || !TryParseXmlTvTime(stopRaw, out var endUtc)
                || endUtc <= startUtc)
            {
                return null;
            }

            var title = GetElementText(element, "title") ?? "Untitled program";
            var description = GetElementText(element, "desc");
            streamIdsByChannelId.TryGetValue(channelId, out var streamId);

            return new EpgProgram
            {
                IptvServiceAccountId = serviceId,
                ChannelId = channelId,
                StreamId = streamId == 0 ? null : streamId,
                StartUtc = startUtc,
                EndUtc = endUtc,
                Title = title,
                Description = description,
                ImportedAtUtc = importedAtUtc
            };
        }

        private static async Task<XElement> ReadCurrentElementAsync(
            XmlReader reader,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var elementXml = await reader.ReadOuterXmlAsync();
            cancellationToken.ThrowIfCancellationRequested();
            return XElement.Parse(elementXml, LoadOptions.None);
        }

        private static string? GetElementText(XElement element, string localName)
        {
            var value = element
                .Elements()
                .FirstOrDefault(child => child.Name.LocalName.Equals(
                    localName,
                    StringComparison.OrdinalIgnoreCase))
                ?.Value
                .Trim();

            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        private static bool TryParseXmlTvTime(string? value, out DateTime utc)
        {
            utc = default;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var trimmed = value.Trim();
            if (trimmed.Length < 14)
            {
                return false;
            }

            var datePart = trimmed[..14];
            var offsetPart = trimmed[14..].Trim();

            if (offsetPart.Length == 5
                && (offsetPart[0] == '+' || offsetPart[0] == '-')
                && offsetPart[3] != ':')
            {
                offsetPart = string.Concat(offsetPart.AsSpan(0, 3), ":", offsetPart.AsSpan(3, 2));
            }

            if (!string.IsNullOrWhiteSpace(offsetPart)
                && DateTimeOffset.TryParseExact(
                    $"{datePart} {offsetPart}",
                    "yyyyMMddHHmmss zzz",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var offsetDateTime))
            {
                utc = offsetDateTime.UtcDateTime;
                return true;
            }

            if (DateTime.TryParseExact(
                datePart,
                "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal,
                out var localDateTime))
            {
                utc = localDateTime.ToUniversalTime();
                return true;
            }

            return false;
        }

        private static async Task SaveBatchAsync<TEntity>(
            AppDbContext db,
            List<TEntity> batch,
            CancellationToken cancellationToken)
            where TEntity : class
        {
            if (batch.Count == 0)
            {
                return;
            }

            db.Set<TEntity>().AddRange(batch);
            await db.SaveChangesAsync(cancellationToken);
            batch.Clear();
            db.ChangeTracker.Clear();
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            await StopAsync();
            _refreshGate.Dispose();
        }
    }
}
