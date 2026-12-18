// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Net;
using System.Net.Http.Headers;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public sealed partial class M3uPlaylistService : ILiveProviderService, IDisposable
    {
        private const string UncategorizedCategoryId = "m3u-uncategorized";
        private const string UncategorizedCategoryName = "(Uncategorized)";

        private readonly ILogger<M3uPlaylistService> _logger;
        private readonly HttpClient _httpClient;

        private IptvServiceAccount? _serviceAccount;

        public M3uPlaylistService(ILogger<M3uPlaylistService> logger)
        {
            _logger = logger;

            var handler = new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                PooledConnectionLifetime = TimeSpan.FromMinutes(10),
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
                MaxConnectionsPerServer = 4
            };

            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
                "(KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36 Edg/143.0.0.0");
            _httpClient.DefaultRequestHeaders.Accept.Clear();
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("audio/x-mpegurl"));
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.apple.mpegurl", 0.9));
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/plain", 0.8));
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*", 0.5));
        }

        public IptvServiceType ServiceType => IptvServiceType.M3uPlaylist;

        public async Task<IOperationResult<SubscriptionInfo?>> AuthenticateAsync(IptvServiceAccount serviceAccount)
        {
            _serviceAccount = serviceAccount;

            try
            {
                var playlist = await LoadPlaylistAsync(serviceAccount);
                if (string.IsNullOrWhiteSpace(serviceAccount.EpgSourceUrl)
                    && !string.IsNullOrWhiteSpace(playlist.EpgSourceUrl))
                {
                    serviceAccount.EpgSourceUrl = playlist.EpgSourceUrl;
                }

                if (playlist.Streams.Count == 0)
                {
                    return new ErrorResult<SubscriptionInfo?>("M3U playlist contains no playable streams");
                }

                return new SuccessResult<SubscriptionInfo?>(
                    new SubscriptionInfo
                    {
                        Name = serviceAccount.FriendlyName,
                        IsActive = true
                    });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "M3U playlist authentication failed.");
                return new FailureResult<SubscriptionInfo?>(ex);
            }
        }

        public async Task<IOperationResult<List<LiveCategory>?>> GetLiveCategoriesAsync()
        {
            try
            {
                var playlist = await LoadCurrentPlaylistAsync();
                return new SuccessResult<List<LiveCategory>?>(playlist.Categories);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read M3U playlist categories.");
                return new FailureResult<List<LiveCategory>?>(ex);
            }
        }

        public async Task<IOperationResult<List<LiveStream>?>> GetLiveStreamsAsync()
        {
            try
            {
                var playlist = await LoadCurrentPlaylistAsync();
                return new SuccessResult<List<LiveStream>?>(playlist.Streams);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read M3U playlist streams.");
                return new FailureResult<List<LiveStream>?>(ex);
            }
        }

        public Task<IOperationResult<string>> GetLiveStreamUrlAsync(LiveStream liveStream)
        {
            IOperationResult<string> result =
                !string.IsNullOrWhiteSpace(liveStream.DirectSource)
                    ? new SuccessResult<string>(liveStream.DirectSource)
                    : new ErrorResult<string>("M3U stream URL is missing");

            return Task.FromResult(result);
        }

        public async Task<IOperationResult> GetXmlTvAsync(
            Func<Stream, CancellationToken, Task> readAsync,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (_serviceAccount is null)
                {
                    return new ErrorResult("No active M3U playlist service is selected.");
                }

                var epgSourceUrl = _serviceAccount.EpgSourceUrl;
                if (string.IsNullOrWhiteSpace(epgSourceUrl))
                {
                    var playlist = await LoadPlaylistAsync(_serviceAccount);
                    epgSourceUrl = playlist.EpgSourceUrl;
                }

                if (string.IsNullOrWhiteSpace(epgSourceUrl))
                {
                    return new ErrorResult("No EPG URL is configured for the M3U playlist service.");
                }

                epgSourceUrl = ResolvePlaylistReference(_serviceAccount.ServiceUrl, epgSourceUrl) ?? epgSourceUrl;
                await using var xmlStream = await OpenXmlTvStreamAsync(
                    epgSourceUrl,
                    cancellationToken);
                await readAsync(xmlStream, cancellationToken);

                return new SuccessResult();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "M3U XMLTV EPG import failed.");
                return new FailureResult(ex);
            }
        }

        private Task<ParsedM3uPlaylist> LoadCurrentPlaylistAsync()
        {
            if (_serviceAccount is null)
            {
                throw new InvalidOperationException("No active M3U playlist service is selected.");
            }

            return LoadPlaylistAsync(_serviceAccount);
        }

        private async Task<ParsedM3uPlaylist> LoadPlaylistAsync(IptvServiceAccount serviceAccount)
        {
            if (string.IsNullOrWhiteSpace(serviceAccount.ServiceUrl))
            {
                throw new InvalidOperationException("M3U playlist source is empty.");
            }

            var content = await ReadPlaylistContentAsync(serviceAccount.ServiceUrl);
            var playlist = Parse(content, serviceAccount.ServiceUrl);

            if (string.IsNullOrWhiteSpace(serviceAccount.EpgSourceUrl)
                && !string.IsNullOrWhiteSpace(playlist.EpgSourceUrl))
            {
                serviceAccount.EpgSourceUrl = playlist.EpgSourceUrl;
            }

            return playlist;
        }

        private async Task<string> ReadPlaylistContentAsync(string source)
        {
            var trimmed = source.Trim();
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
            {
                if (uri.IsFile)
                {
                    return await File.ReadAllTextAsync(uri.LocalPath);
                }

                if (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                    using var response = await _httpClient.SendAsync(
                        request,
                        HttpCompletionOption.ResponseHeadersRead);

                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                }
            }

            if (File.Exists(trimmed))
            {
                return await File.ReadAllTextAsync(trimmed);
            }

            throw new FileNotFoundException("M3U playlist source was not found.");
        }

        private async Task<Stream> OpenXmlTvStreamAsync(
            string source,
            CancellationToken cancellationToken)
        {
            var trimmed = source.Trim();
            Stream sourceStream;

            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
            {
                if (uri.IsFile)
                {
                    sourceStream = File.OpenRead(uri.LocalPath);
                    return await OpenPossiblyCompressedXmlStreamAsync(
                        sourceStream,
                        uri.LocalPath,
                        cancellationToken);
                }

                if (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                {
                    var request = new HttpRequestMessage(HttpMethod.Get, uri);
                    request.Headers.Accept.Clear();
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml", 0.9));
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/gzip", 0.8));
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*", 0.5));
                    var response = await _httpClient.SendAsync(
                        request,
                        HttpCompletionOption.ResponseHeadersRead,
                        cancellationToken);

                    response.EnsureSuccessStatusCode();
                    sourceStream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    return await OpenPossiblyCompressedXmlStreamAsync(
                        new ResponseOwnedStream(sourceStream, response),
                        uri.AbsolutePath,
                        cancellationToken);
                }
            }

            if (File.Exists(trimmed))
            {
                sourceStream = File.OpenRead(trimmed);
                return await OpenPossiblyCompressedXmlStreamAsync(
                    sourceStream,
                    trimmed,
                    cancellationToken);
            }

            throw new FileNotFoundException("M3U EPG source was not found.");
        }

        private static async Task<Stream> OpenPossiblyCompressedXmlStreamAsync(
            Stream sourceStream,
            string sourceName,
            CancellationToken cancellationToken)
        {
            var first = sourceStream.ReadByte();
            var second = sourceStream.ReadByte();
            if (first < 0)
            {
                return sourceStream;
            }

            var prefixedStream = new PrefixedStream(
                second < 0 ? [(byte)first] : [(byte)first, (byte)second],
                sourceStream);

            var isGzip = first == 0x1f && second == 0x8b;

            if (!isGzip)
            {
                return prefixedStream;
            }

            await Task.CompletedTask;
            return new GZipStream(prefixedStream, CompressionMode.Decompress);
        }

        private static ParsedM3uPlaylist Parse(string content, string playlistSource)
        {
            var streams = new List<LiveStream>();
            var categoriesById = new Dictionary<string, LiveCategory>(StringComparer.Ordinal);
            var categoryIdsByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var seenEntryKeys = new HashSet<string>(StringComparer.Ordinal);
            var usedStreamIds = new HashSet<long>();
            var duplicateStreamKeys = new Dictionary<string, int>(StringComparer.Ordinal);
            string? epgSourceUrl = null;

            PendingStream? pending = null;
            string? extGroup = null;
            var streamNumber = 1;

            foreach (var rawLine in EnumerateLines(content))
            {
                var line = rawLine.Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                if (line.StartsWith("#EXTM3U", StringComparison.OrdinalIgnoreCase))
                {
                    var attributes = ParseAttributes(line["#EXTM3U".Length..]);
                    epgSourceUrl = ResolvePlaylistReference(
                        playlistSource,
                        GetFirstAttribute(
                        attributes,
                        "x-tvg-url",
                        "url-tvg",
                        "tvg-url",
                            "epg-url"));
                    continue;
                }

                if (line.StartsWith("#EXTGRP:", StringComparison.OrdinalIgnoreCase))
                {
                    extGroup = line["#EXTGRP:".Length..].Trim();
                    continue;
                }

                if (line.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
                {
                    pending = ParseExtInf(line);
                    if (string.IsNullOrWhiteSpace(pending.GroupTitle) && !string.IsNullOrWhiteSpace(extGroup))
                    {
                        pending.GroupTitle = extGroup;
                    }
                    extGroup = null;
                    continue;
                }

                if (line.StartsWith('#'))
                {
                    continue;
                }

                if (pending is null)
                {
                    pending = new PendingStream
                    {
                        Name = line
                    };
                }

                var rawStreamUrl = line;
                var streamUrl = ResolvePlaylistReference(playlistSource, rawStreamUrl) ?? rawStreamUrl;
                var groupTitle = string.IsNullOrWhiteSpace(pending.GroupTitle)
                    ? UncategorizedCategoryName
                    : pending.GroupTitle.Trim();
                var categoryId = GetCategoryId(groupTitle, categoryIdsByName);

                if (!categoriesById.ContainsKey(categoryId))
                {
                    categoriesById[categoryId] = new LiveCategory
                    {
                        CategoryId = categoryId,
                        CategoryName = groupTitle
                    };
                }

                var name = FirstNonEmpty(pending.Name, pending.TvgName, rawStreamUrl)!;
                var entryKey = CreateStreamEntryKey(streamUrl, categoryId, name, pending.TvgId);
                if (!seenEntryKeys.Add(entryKey))
                {
                    pending = null;
                    continue;
                }

                var streamId = CreateUniqueStreamId(
                    streamUrl,
                    entryKey,
                    usedStreamIds,
                    duplicateStreamKeys);

                var stream = new LiveStream
                {
                    Num = streamNumber++,
                    StreamType = "live",
                    StreamId = streamId,
                    Name = name,
                    StreamIcon = FirstNonEmpty(pending.StreamIcon, pending.Logo),
                    EpgChannelId = pending.TvgId,
                    CategoryId = categoryId,
                    CategoryIds = [],
                    DirectSource = streamUrl,
                    ContainerExtension = GetContainerExtension(streamUrl),
                    TvgName = pending.TvgName,
                    GroupTitle = groupTitle,
                    Catchup = pending.GetAttribute("catchup"),
                    CatchupSource = pending.GetAttribute("catchup-source"),
                    CatchupDays = pending.GetAttribute("catchup-days"),
                    Timeshift = FirstNonEmpty(pending.GetAttribute("timeshift"), pending.GetAttribute("tvg-shift")),
                    Radio = pending.GetAttribute("radio"),
                    ParentCode = pending.GetAttribute("parent-code"),
                    AudioTrack = pending.GetAttribute("audio-track"),
                    AspectRatio = pending.GetAttribute("aspect-ratio"),
                    RawM3uAttributes = pending.Attributes.Count > 0
                        ? JsonSerializer.Serialize(pending.Attributes)
                        : null
                };

                streams.Add(stream);
                pending = null;
            }

            foreach (var category in categoriesById.Values)
            {
                category.StreamCount = streams.Count(stream => stream.CategoryId == category.CategoryId);
            }

            return new ParsedM3uPlaylist(
                categoriesById.Values.OrderBy(category => category.CategoryName).ToList(),
                streams,
                epgSourceUrl);
        }

        private static PendingStream ParseExtInf(string line)
        {
            var value = line["#EXTINF:".Length..];
            var commaIndex = IndexOfUnquotedComma(value);
            var info = commaIndex >= 0 ? value[..commaIndex] : value;
            var name = commaIndex >= 0 ? value[(commaIndex + 1)..].Trim() : null;
            var attributes = ParseAttributes(info);

            return new PendingStream
            {
                Name = name,
                Attributes = attributes,
                TvgId = GetFirstAttribute(attributes, "tvg-id"),
                TvgName = GetFirstAttribute(attributes, "tvg-name"),
                StreamIcon = GetFirstAttribute(attributes, "tvg-logo"),
                Logo = GetFirstAttribute(attributes, "logo"),
                GroupTitle = GetFirstAttribute(attributes, "group-title")
            };
        }

        private static int IndexOfUnquotedComma(string value)
        {
            var inQuote = false;
            for (var i = 0; i < value.Length; i++)
            {
                if (value[i] == '"')
                {
                    inQuote = !inQuote;
                }
                else if (value[i] == ',' && !inQuote)
                {
                    return i;
                }
            }

            return -1;
        }

        private static Dictionary<string, string> ParseAttributes(string value)
        {
            var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match match in M3uAttributeRegex().Matches(value))
            {
                var key = match.Groups["name"].Value.Trim();
                var attrValue =
                    match.Groups["quoted"].Success ? match.Groups["quoted"].Value :
                    match.Groups["single"].Success ? match.Groups["single"].Value :
                    match.Groups["unquoted"].Value;

                if (!string.IsNullOrWhiteSpace(key))
                {
                    attributes[key] = attrValue.Trim();
                }
            }

            return attributes;
        }

        private static string? GetFirstAttribute(
            IReadOnlyDictionary<string, string> attributes,
            params string[] names)
        {
            foreach (var name in names)
            {
                if (attributes.TryGetValue(name, out var value)
                    && !string.IsNullOrWhiteSpace(value))
                {
                    return value.Trim();
                }
            }

            return null;
        }

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

        private static string? ResolvePlaylistReference(string playlistSource, string? reference)
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                return null;
            }

            var trimmedReference = reference.Trim();
            if (Uri.TryCreate(trimmedReference, UriKind.Absolute, out var absoluteReference))
            {
                return absoluteReference.IsFile
                    ? absoluteReference.LocalPath
                    : trimmedReference;
            }

            var trimmedSource = playlistSource.Trim();
            if (TryGetLocalPlaylistDirectory(trimmedSource, out var localDirectory))
            {
                return Path.GetFullPath(Path.Combine(localDirectory, trimmedReference));
            }

            if (Uri.TryCreate(trimmedSource, UriKind.Absolute, out var sourceUri)
                && !sourceUri.IsFile)
            {
                return new Uri(sourceUri, trimmedReference).ToString();
            }

            return trimmedReference;
        }

        private static bool TryGetLocalPlaylistDirectory(string playlistSource, out string directory)
        {
            directory = string.Empty;

            if (Uri.TryCreate(playlistSource, UriKind.Absolute, out var sourceUri)
                && sourceUri.IsFile)
            {
                directory = Path.GetDirectoryName(sourceUri.LocalPath) ?? string.Empty;
                return directory.Length > 0;
            }

            if (File.Exists(playlistSource)
                || Path.IsPathFullyQualified(playlistSource))
            {
                directory = Path.GetDirectoryName(Path.GetFullPath(playlistSource)) ?? string.Empty;
                return directory.Length > 0;
            }

            return false;
        }

        private static string GetCategoryId(
            string groupTitle,
            Dictionary<string, string> categoryIdsByName)
        {
            if (string.Equals(groupTitle, UncategorizedCategoryName, StringComparison.OrdinalIgnoreCase))
            {
                return UncategorizedCategoryId;
            }

            if (categoryIdsByName.TryGetValue(groupTitle, out var categoryId))
            {
                return categoryId;
            }

            categoryId = "m3u-" + Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(groupTitle.Trim().ToUpperInvariant())))[..12].ToLowerInvariant();
            categoryIdsByName[groupTitle] = categoryId;
            return categoryId;
        }

        private static long CreateStableStreamId(string streamUrl)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(streamUrl.Trim()));
            var value = BitConverter.ToInt64(hash, 0) & long.MaxValue;
            return value == 0 ? 1 : value;
        }

        private static long CreateUniqueStreamId(
            string streamUrl,
            string entryKey,
            HashSet<long> usedStreamIds,
            Dictionary<string, int> duplicateStreamKeys)
        {
            var streamId = CreateStableStreamId(streamUrl);
            if (usedStreamIds.Add(streamId))
            {
                return streamId;
            }

            var duplicateOrdinal = duplicateStreamKeys.TryGetValue(entryKey, out var currentOrdinal)
                ? currentOrdinal + 1
                : 1;

            while (true)
            {
                duplicateStreamKeys[entryKey] = duplicateOrdinal;
                streamId = CreateStableStreamId($"{entryKey}|duplicate:{duplicateOrdinal}");
                if (usedStreamIds.Add(streamId))
                {
                    return streamId;
                }

                duplicateOrdinal++;
            }
        }

        private static string CreateStreamEntryKey(
            string streamUrl,
            string categoryId,
            string name,
            string? tvgId) =>
            string.Join(
                '|',
                streamUrl.Trim(),
                categoryId.Trim(),
                name.Trim(),
                tvgId?.Trim() ?? string.Empty);

        private static string? GetContainerExtension(string streamUrl)
        {
            if (!Uri.TryCreate(streamUrl, UriKind.Absolute, out var uri))
            {
                return null;
            }

            var extension = Path.GetExtension(uri.AbsolutePath);
            return string.IsNullOrWhiteSpace(extension)
                ? null
                : extension.TrimStart('.').ToLowerInvariant();
        }

        private static IEnumerable<string> EnumerateLines(string content)
        {
            using var reader = new StringReader(content);
            while (reader.ReadLine() is { } line)
            {
                yield return line;
            }
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }

        [GeneratedRegex("(?<name>[A-Za-z0-9_-]+)=(?:\"(?<quoted>[^\"]*)\"|'(?<single>[^']*)'|(?<unquoted>\\S+))")]
        private static partial Regex M3uAttributeRegex();

        private sealed record ParsedM3uPlaylist(
            List<LiveCategory> Categories,
            List<LiveStream> Streams,
            string? EpgSourceUrl);

        private sealed class ResponseOwnedStream : Stream
        {
            private readonly Stream _inner;
            private readonly HttpResponseMessage _response;

            public ResponseOwnedStream(Stream inner, HttpResponseMessage response)
            {
                _inner = inner;
                _response = response;
            }

            public override bool CanRead => _inner.CanRead;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override void Flush() => _inner.Flush();
            public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
            public override ValueTask<int> ReadAsync(
                Memory<byte> buffer,
                CancellationToken cancellationToken = default) =>
                _inner.ReadAsync(buffer, cancellationToken);
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _inner.Dispose();
                    _response.Dispose();
                }

                base.Dispose(disposing);
            }

            public override async ValueTask DisposeAsync()
            {
                await _inner.DisposeAsync();
                _response.Dispose();
                await base.DisposeAsync();
            }
        }

        private sealed class PrefixedStream : Stream
        {
            private readonly byte[] _prefix;
            private readonly Stream _inner;
            private int _prefixPosition;

            public PrefixedStream(byte[] prefix, Stream inner)
            {
                _prefix = prefix;
                _inner = inner;
            }

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override void Flush() => _inner.Flush();

            public override int Read(byte[] buffer, int offset, int count)
            {
                var read = ReadPrefix(buffer.AsSpan(offset, count));
                return read == count ? read : read + _inner.Read(buffer, offset + read, count - read);
            }

            public override async ValueTask<int> ReadAsync(
                Memory<byte> buffer,
                CancellationToken cancellationToken = default)
            {
                var read = ReadPrefix(buffer.Span);
                return read == buffer.Length
                    ? read
                    : read + await _inner.ReadAsync(buffer[read..], cancellationToken);
            }

            private int ReadPrefix(Span<byte> buffer)
            {
                if (_prefixPosition >= _prefix.Length || buffer.Length == 0)
                {
                    return 0;
                }

                var count = Math.Min(buffer.Length, _prefix.Length - _prefixPosition);
                _prefix.AsSpan(_prefixPosition, count).CopyTo(buffer);
                _prefixPosition += count;
                return count;
            }

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _inner.Dispose();
                }

                base.Dispose(disposing);
            }

            public override async ValueTask DisposeAsync()
            {
                await _inner.DisposeAsync();
                await base.DisposeAsync();
            }
        }

        private sealed class PendingStream
        {
            public string? Name { get; set; }
            public string? TvgId { get; set; }
            public string? TvgName { get; set; }
            public string? StreamIcon { get; set; }
            public string? Logo { get; set; }
            public string? GroupTitle { get; set; }
            public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

            public string? GetAttribute(string name) =>
                Attributes.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value)
                    ? value.Trim()
                    : null;
        }
    }
}
