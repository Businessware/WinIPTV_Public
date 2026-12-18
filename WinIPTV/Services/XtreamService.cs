// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using PuppeteerSharp;
using WinIPTV.Domain;

namespace WinIPTV.Services
{
    /// <summary>
    /// Memory-minimized Xtream API service:
    /// - HttpClient first (low memory)
    /// - Optional Puppeteer fallback only when needed (higher memory, short-lived)
    /// </summary>
    public sealed partial class XtreamService : IXtreamService, IAsyncDisposable
    {
        [GeneratedRegex(@"<pre[^>]*>(.*?)</pre>", RegexOptions.Singleline)]
        private static partial Regex ContentFilterRegex();

        [GeneratedRegex(@"(?<={)[^}]+(?=})")]
        private static partial Regex ExtractParameters();

        private static readonly JsonSerializerOptions XtreamJsonOptions = new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        private const int JsonPuppeteerTimeoutMilliseconds = 30_000;
        private const int XmlTvPuppeteerTimeoutMilliseconds = 10 * 60 * 1000;

        private readonly ILogger<XtreamService> _logger;
        private readonly AppSettings _appSettings;
        private readonly Profile _profile;

        // Single gate: prevents parallel Puppeteer launch + avoids concurrent auth state churn.
        private readonly SemaphoreSlim _lock = new(1, 1);

        private IptvServiceAccount? _serviceAccount;

        // HttpClient is cheap and should be reused.
        private readonly HttpClient _httpClient;

        // Toggle fallback (keep true unless you want to hard-disable Puppeteer completely)
        private readonly bool _enablePuppeteerFallback = true;

        // Download Chromium only if we cannot find an installed browser executable
        private static readonly Lazy<Task> ChromiumDownloadOnce = new(EnsureChromiumDownloadedAsync);

        private static async Task EnsureChromiumDownloadedAsync()
        {
            var fetcher = new BrowserFetcher();
            await fetcher.DownloadAsync();
        }

        public XtreamService(
            ILogger<XtreamService> logger,
            AppSettings appSettings)
        {
            _logger = logger;
            _appSettings = appSettings;

            _profile = _appSettings.XtreamAPI.Profiles[_appSettings.XtreamAPI.DefaultProfile];

            // Build a conservative HttpClient: minimal overhead, decompression, reuse connections.
            var handler = new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                PooledConnectionLifetime = TimeSpan.FromMinutes(10),
                PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
                MaxConnectionsPerServer = 8
            };

            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            // These headers approximate your “browser-like” behavior without heavy chromium.
            // Keep these lean; avoid adding tons of headers unless required by your provider.
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
                "(KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36 Edg/143.0.0.0");

            _httpClient.DefaultRequestHeaders.Accept.Clear();
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html", 0.9));
            _httpClient.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9,en-ZA;q=0.8");
            _httpClient.DefaultRequestHeaders.ConnectionClose = false;
        }

        public async ValueTask DisposeAsync()
        {
            try
            { _httpClient.Dispose(); }
            catch { /* ignore */ }
            _lock.Dispose();
            await Task.CompletedTask;
        }

        // =========================
        // Core HTTP (HttpClient-first)
        // =========================

        private async Task<string> GetJsonAsync(string xtreamUrl)
        {
                // A single lock is fine here because your service is stateful (_serviceAccount),
            // and Puppeteer fallback must never run concurrently anyway.
            await _lock.WaitAsync();
            try
            {
                // 1) Try HttpClient first (very low memory footprint)
                try
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, xtreamUrl);
                    using var resp = await _httpClient.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);

                    if (!resp.IsSuccessStatusCode)
                    {
                        // 403/401 is a common “block non-browser” signal
                        _logger.LogWarning("Xtream HTTP {Status}", (int)resp.StatusCode);
                        throw new HttpRequestException($"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}");
                    }

                    var content = await resp.Content.ReadAsStringAsync();
                    var json = ExtractJsonFromContent(content);

                    // Validate JSON quickly; if invalid, we may need Puppeteer.
                    if (LooksLikeJson(json))
                    {
                        return json;
                    }

                    _logger.LogInformation("HttpClient returned non-JSON content; falling back Chromium");
                }
                catch (Exception ex) when (_enablePuppeteerFallback)
                {
                    _logger.LogInformation(ex, "HttpClient call failed; falling back to Chromium");
                }

                // 2) Fallback: Puppeteer (high memory) - short-lived and disposed immediately
                if (!_enablePuppeteerFallback)
                {
                    throw new InvalidOperationException(
                        "Puppeteer fallback disabled and HttpClient request did not return valid JSON.");
                }

                return await GetJsonViaPuppeteerOnceAsync(xtreamUrl);
            }
            finally
            {
                _lock.Release();
            }
        }

        private static string ExtractJsonFromContent(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return "";
            }

            var match = ContentFilterRegex().Match(content);
            if (match.Success)
            {
                return WebUtility.HtmlDecode(match.Groups[1].Value.Trim()) ?? "";
            }

            return content.Trim();
        }

        private static bool LooksLikeJson(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                return false;
            }

            // Fast heuristic + parse validation
            var t = s.TrimStart();
            if (!(t.StartsWith('{') || t.StartsWith('[')))
            {
                return false;
            }

            try
            {
                _ = JsonDocument.Parse(s);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task<T> GetAsync<T>(string xtreamUrl)
        {
            var json = await GetJsonAsync(xtreamUrl);
#if DEBUG
            if (typeof(T) == typeof(List<VodStream>))
            {
                var path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WinIPTV",
                    "Debug",
                    $"xtream-vod-streams-{DateTime.Now:yyyyMMdd-HHmmss}.json");

                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await File.WriteAllTextAsync(path, json);
            }
#endif
            try
            {
                return JsonSerializer.Deserialize<T>(json, XtreamJsonOptions)!;
            }
            catch (JsonException ex)
            {
                _logger.LogError(
                    ex,
                    "Xtream JSON deserialize failed for {Type}. Path={JsonPath}, Line={LineNumber}, Byte={BytePosition}",
                    typeof(T).Name,
                    ex.Path,
                    ex.LineNumber,
                    ex.BytePositionInLine);

                throw;
            }
        }

        // =========================
        // Puppeteer fallback (single-use)
        // =========================

        private async Task<string> GetJsonViaPuppeteerOnceAsync(string xtreamUrl)
        {
            var json = await GetTextViaPuppeteerOnceAsync(
                xtreamUrl,
                JsonPuppeteerTimeoutMilliseconds);

            if (!LooksLikeJson(json))
            {
                throw new Exception("Puppeteer fallback did not return valid JSON.");
            }

            return json;
        }

        private async Task<string> GetTextViaPuppeteerOnceAsync(
            string xtreamUrl,
            int navigationTimeoutMilliseconds)
        {
            // Prefer installed browsers; only download Chromium if none found.
            string? exePath = BrowserExecutableLocator.Find();

            if (exePath is null)
            {
                _logger.LogInformation(
                    "No installed Chromium-based browser found; downloaded Chromium.");
                await ChromiumDownloadOnce.Value;
            }

            var launchOptions = new LaunchOptions
            {
                Headless = true,
                ExecutablePath = exePath, // null => PuppeteerSharp uses downloaded Chromium
                Args =
                [
                    "--no-sandbox",
                    "--disable-setuid-sandbox",
                    "--disable-gpu",
                    "--disable-extensions",
                    "--disable-background-networking",
                    "--disable-default-apps",
                    "--disable-sync",
                    "--disable-translate",
                    "--disable-component-update",
                    "--disable-breakpad",
                    "--no-first-run",
                    "--no-default-browser-check",
                    "--mute-audio",
                    "--blink-settings=imagesEnabled=false",
                    "--disable-features=Translate,BackForwardCache,MediaRouter"
                ]
            };

            await using var browser = await Puppeteer.LaunchAsync(launchOptions);
            await using var page = await browser.NewPageAsync();
            page.DefaultNavigationTimeout = navigationTimeoutMilliseconds;
            page.DefaultTimeout = navigationTimeoutMilliseconds;

            // Keep it “browser-like” (some providers care).
            await page.SetUserAgentAsync(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
                "(KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36 Edg/143.0.0.0");

            await page.SetCacheEnabledAsync(false);

            // Block heavy resource types; we only want the response body.
            await page.SetRequestInterceptionAsync(true);
            page.Request += async (_, e) =>
            {
                try
                {
                    var rt = e.Request.ResourceType;
                    if (rt is ResourceType.Image
                        or ResourceType.Font
                        or ResourceType.Media
                        or ResourceType.StyleSheet)
                    {
                        await e.Request.AbortAsync();
                    }
                    else
                    {
                        await e.Request.ContinueAsync();
                    }
                }
                catch
                {
                    try
                    { await e.Request.ContinueAsync(); }
                    catch { /* ignore */ }
                }
            };

            var response = await page.GoToAsync(xtreamUrl, new NavigationOptions
            {
                WaitUntil = [WaitUntilNavigation.DOMContentLoaded],
                Timeout = navigationTimeoutMilliseconds
            }) ?? throw new Exception("Navigation failed or response is null.");

            var content = await response.TextAsync();

            // Ensure the browser is torn down quickly (minimize lingering processes)
            try
            { await page.CloseAsync(); }
            catch { /* ignore */ }
            try
            { await browser.CloseAsync(); }
            catch { /* ignore */ }

            return ExtractJsonFromContent(content);
        }

        // =========================
        // URL building
        // =========================

        private string? GetApiUrl(string format, ActionIdentifiers? ids = null)
        {
            if (_serviceAccount == null)
            {
                return null;
            }

            MatchCollection parms = ExtractParameters().Matches(format);
            string url = format.ToLowerInvariant();

            foreach (object? parm in parms)
            {
                string replace = '{' + parm?.ToString()?.ToLowerInvariant() + '}';
                if (string.IsNullOrEmpty(replace))
                {
                    continue;
                }

                switch (replace)
                {
                    case "{serverurl}":
                        url = url.Replace(replace, _serviceAccount.ServiceUrl, StringComparison.OrdinalIgnoreCase);
                        break;

                    // IMPORTANT: query-string values must be URL-encoded (not HTML-encoded).
                    case "{username}":
                        url = url.Replace(replace, WebUtility.UrlEncode(_serviceAccount.Username), StringComparison.OrdinalIgnoreCase);
                        break;

                    case "{password}":
                        url = url.Replace(replace, WebUtility.UrlEncode(_serviceAccount.Password), StringComparison.OrdinalIgnoreCase);
                        break;

                    case "{seriesid}":
                        url = url.Replace(replace, ids?.SeriesId.ToString(), StringComparison.OrdinalIgnoreCase);
                        break;

                    case "{sid}":
                        url = url.Replace(replace, ids?.sid, StringComparison.OrdinalIgnoreCase);
                        break;

                    case "{stype}":
                        url = url.Replace(replace, ids?.stype, StringComparison.OrdinalIgnoreCase);
                        break;

                    default:
                        break;
                }
            }

            return url;
        }

        private string GetSafeUrlShapeForLog(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return "(unparseable url)";
            }

            var path = uri.AbsolutePath;
            if (_serviceAccount is not null)
            {
                path = ReplaceSensitivePathValue(path, _serviceAccount.Username);
                path = ReplaceSensitivePathValue(path, _serviceAccount.Password);
                path = ReplaceSensitivePathValue(path, WebUtility.UrlEncode(_serviceAccount.Username));
                path = ReplaceSensitivePathValue(path, WebUtility.UrlEncode(_serviceAccount.Password));
            }

            var authority = uri.IsDefaultPort
                ? uri.Host
                : $"{uri.Host}:{uri.Port}";

            return $"{uri.Scheme}://{authority}{path}";
        }

        private static string ReplaceSensitivePathValue(string path, string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? path
                : path.Replace(value, "***", StringComparison.Ordinal);
        }

        // =========================
        // IXtreamService API
        // =========================

        public async Task<IOperationResult<List<LiveCategory>?>> GetLiveCategoriesAsync()
        {
            try
            {
                string? url = GetApiUrl(_profile.UrlFormat[nameof(GetLiveCategoriesAsync)]);
                if (!string.IsNullOrEmpty(url))
                {
                    var value = await GetAsync<List<LiveCategory>>(url);
                    return new SuccessResult<List<LiveCategory>?>(value);
                }
                return new ErrorResult<List<LiveCategory>?>($"{nameof(GetLiveCategoriesAsync)}: URL is invalid");
            }
            catch (Exception ex)
            {
                return new FailureResult<List<LiveCategory>?>(ex);
            }
        }

        public async Task<IOperationResult<List<VodCategory>?>> GetVodCategoriesAsync()
        {
            try
            {
                string? url = GetApiUrl(_profile.UrlFormat[nameof(GetVodCategoriesAsync)]);
                if (!string.IsNullOrEmpty(url))
                {
                    var value = await GetAsync<List<VodCategory>>(url);
                    return new SuccessResult<List<VodCategory>?>(value);
                }
                return new ErrorResult<List<VodCategory>?>($"{nameof(GetVodCategoriesAsync)}: URL is invalid");
            }
            catch (Exception ex)
            {
                return new FailureResult<List<VodCategory>?>(ex);
            }
        }

        public async Task<IOperationResult<List<SeriesCategory>?>> GetSeriesCategoriesAsync()
        {
            try
            {
                string? url = GetApiUrl(_profile.UrlFormat[nameof(GetSeriesCategoriesAsync)]);
                if (!string.IsNullOrEmpty(url))
                {
                    var value = await GetAsync<List<SeriesCategory>>(url);
                    return new SuccessResult<List<SeriesCategory>?>(value);
                }
                return new ErrorResult<List<SeriesCategory>?>($"{nameof(GetSeriesCategoriesAsync)}: URL is invalid");
            }
            catch (Exception ex)
            {
                return new FailureResult<List<SeriesCategory>?>(ex);
            }
        }

        public async Task<IOperationResult<List<LiveStream>?>> GetLiveStreamsAsync()
        {
            try
            {
                string? url = GetApiUrl(_profile.UrlFormat[nameof(GetLiveStreamsAsync)]);
                if (!string.IsNullOrEmpty(url))
                {
                    var value = await GetAsync<List<LiveStream>>(url);
                    return new SuccessResult<List<LiveStream>?>(value);
                }
                return new ErrorResult<List<LiveStream>?>($"{nameof(GetLiveStreamsAsync)}: URL is invalid");
            }
            catch (Exception ex)
            {
                return new FailureResult<List<LiveStream>?>(ex);
            }
        }

        public async Task<IOperationResult<List<VodStream>?>> GetVodStreamsAsync()
        {
            try
            {
                string? url = GetApiUrl(_profile.UrlFormat[nameof(GetVodStreamsAsync)]);
                if (!string.IsNullOrEmpty(url))
                {
                    var value = await GetAsync<List<VodStream>>(url);
                    return new SuccessResult<List<VodStream>?>(value);
                }
                return new ErrorResult<List<VodStream>?>($"{nameof(GetVodStreamsAsync)}: URL is invalid");
            }
            catch (Exception ex)
            {
                return new FailureResult<List<VodStream>?>(ex);
            }
        }

        public async Task<IOperationResult<VodInfo?>> GetVodInfoAsync(VodStream vodStream)
        {
            try
            {
                var ids = new ActionIdentifiers { sid = vodStream.StreamId.ToString() };
                string? url = GetApiUrl(_profile.UrlFormat[nameof(GetVodInfoAsync)], ids);
                if (!string.IsNullOrEmpty(url))
                {
                    var value = await GetAsync<VodInfo>(url);
                    return new SuccessResult<VodInfo?>(value);
                }
                return new ErrorResult<VodInfo?>($"{nameof(GetVodInfoAsync)}: URL is invalid");
            }
            catch (Exception ex)
            {
                return new FailureResult<VodInfo?>(ex);
            }
        }

        public async Task<IOperationResult<List<SeriesItem>?>> GetSeriesItemsAsync()
        {
            try
            {
                string? url = GetApiUrl(_profile.UrlFormat[nameof(GetSeriesItemsAsync)]);
                if (!string.IsNullOrEmpty(url))
                {
                    var value = await GetAsync<List<SeriesItem>>(url);
                    return new SuccessResult<List<SeriesItem>?>(value);
                }
                return new ErrorResult<List<SeriesItem>?>($"{nameof(GetSeriesItemsAsync)}: URL is invalid");
            }
            catch (Exception ex)
            {
                return new FailureResult<List<SeriesItem>?>(ex);
            }
        }

        public async Task<IOperationResult<SeriesInfo?>> GetSeriesInfoAsync(SeriesItem seriesItem)
        {
            try
            {
                var ids = new ActionIdentifiers { SeriesId = seriesItem.SeriesId };
                string? url = GetApiUrl(_profile.UrlFormat[nameof(GetSeriesInfoAsync)], ids);
                if (!string.IsNullOrEmpty(url))
                {
                    var value = await GetAsync<SeriesInfo>(url);
                    return new SuccessResult<SeriesInfo?>(value);
                }
                return new ErrorResult<SeriesInfo?>($"{nameof(GetSeriesInfoAsync)}: URL is invalid");
            }
            catch (Exception ex)
            {
                return new FailureResult<SeriesInfo?>(ex);
            }
        }

        public Task<IOperationResult<SeasonInfo?>> GetSeasonInfoAsync(SeriesInfo seriesInfo, int seasonNumber)
        {
            SeasonInfo? value = seriesInfo.Seasons.FirstOrDefault(s => s.SeasonNumber == seasonNumber);
            IOperationResult<SeasonInfo?> result = value != null
                ? new SuccessResult<SeasonInfo?>(value)
                : new ErrorResult<SeasonInfo?>($"Season {seasonNumber} not found");

            return Task.FromResult(result);
        }

        public Task<IOperationResult<EpisodeStream?>> GetEpisodeStreamAsync(
            SeriesInfo seriesInfo, SeasonInfo seasonInfo, int episodeNumber)
        {
            IOperationResult<EpisodeStream?> result;

            if (seriesInfo.Episodes.TryGetValue(
                    seasonInfo.SeasonNumber.ToString(), out List<EpisodeStream>? episodes)
                    &&
                    episodes != null)
            {
                EpisodeStream? value = episodes.FirstOrDefault(e => e.EpisodeNum == episodeNumber);
                result = value != null
                    ? new SuccessResult<EpisodeStream?>(value)
                    : new ErrorResult<EpisodeStream?>($"Episode {episodeNumber} not found", value);
            }

            result = new ErrorResult<EpisodeStream?>("Incorrect series or season info");

            return Task.FromResult(result);
        }

        public Task<IOperationResult<string>> GetLiveStreamUrlAsync(LiveStream liveStream)
        {
            var ids = new ActionIdentifiers
            {
                sid = liveStream.sid,
                stype = liveStream.stype
            };

            ids.stype ??= _profile.LiveUrlExtension;

            string? url = GetApiUrl(_profile.UrlFormat[nameof(GetLiveStreamUrlAsync)], ids);

            IOperationResult<string> result =
                !string.IsNullOrEmpty(url)
                ? new SuccessResult<string>(url)
                : new ErrorResult<string>(
                    $"{nameof(GetLiveStreamUrlAsync)}: URL could not be created");

#if DEBUG
            _logger.LogInformation(
                "Live stream URL created for {Name} ({StreamId})",
                liveStream.Name,
                liveStream.StreamId);
#endif

            return Task.FromResult(result);
        }

        public Task<IOperationResult<string>> GetVodStreamUrlAsync(VodStream vodStream)
        {
            var ids = new ActionIdentifiers
            {
                sid = vodStream.sid,
                stype = vodStream.stype
            };

            string? url = GetApiUrl(_profile.UrlFormat[nameof(GetVodStreamUrlAsync)], ids);

            IOperationResult<string> result =
                !string.IsNullOrEmpty(url)
                ? new SuccessResult<string>(url)
                : new ErrorResult<string>(
                    $"{nameof(GetVodStreamUrlAsync)}: URL could not be created");

#if DEBUG
            if (!string.IsNullOrWhiteSpace(url))
            {
                _logger.LogInformation(
                    "VOD stream URL created for {Name} ({StreamId}) with extension {ContainerExtension}: {UrlShape}",
                    vodStream.Name,
                    vodStream.StreamId,
                    vodStream.ContainerExtension,
                    GetSafeUrlShapeForLog(url));
            }
#endif

            return Task.FromResult(result);
        }

        public Task<IOperationResult<string>> GetEpisodeStreamUrlAsync(EpisodeStream episodeStream)
        {
            var ids = new ActionIdentifiers
            {
                sid = episodeStream.sid,
                stype = episodeStream.stype
            };

            string? url = GetApiUrl(_profile.UrlFormat[nameof(GetEpisodeStreamUrlAsync)], ids);

            IOperationResult<string> result =
                !string.IsNullOrEmpty(url)
                ? new SuccessResult<string>(url)
                : new ErrorResult<string>(
                    $"{nameof(GetEpisodeStreamUrlAsync)}: URL could not be created");

            return Task.FromResult(result);
        }

        public async Task<IOperationResult<SubscriptionInfo?>> AuthenticateAsync(IptvServiceAccount serviceAccount)
        {
            _serviceAccount = serviceAccount;

            try
            {
                string? url = GetApiUrl(_profile.UrlFormat[nameof(AuthenticateAsync)]);
                if (!string.IsNullOrEmpty(url))
                {
                    AuthenticationResponse value = await GetAsync<AuthenticationResponse>(url);
                    if (value?.UserInfo != null && value.UserInfo.Auth == 1)
                    {
                        var subsInfo = new SubscriptionInfo
                        {
                            Name = serviceAccount.FriendlyName,
                            ExpiryDate = value.UserInfo.ExpiryDate,
                            IsActive = value.UserInfo.Auth != 0,
                        };

                        return subsInfo.IsActive
                            ? new SuccessResult<SubscriptionInfo?>(subsInfo)
                            : new ErrorResult<SubscriptionInfo?>("User not authorised", subsInfo);
                    }
                }

                return new ErrorResult<SubscriptionInfo?>(
                    $"{nameof(AuthenticateAsync)}: Authentication failed");
            }
            catch (Exception ex)
            {
                return new FailureResult<SubscriptionInfo?>(ex);
            }
        }

        public async Task<IOperationResult<ShortEpgEntries?>> GetShortEpgAsync(LiveStream liveStream)
        {
            var ids = new ActionIdentifiers
            {
                sid = liveStream.sid,
            };
            string? url = GetApiUrl(_profile.UrlFormat[nameof(GetShortEpgAsync)], ids);
            if (!string.IsNullOrEmpty(url))
            {
                var value = await GetAsync<ShortEpgEntries>(url);
                return new SuccessResult<ShortEpgEntries?>(value);
            }
            return new ErrorResult<ShortEpgEntries?>($"{nameof(GetShortEpgAsync)}: URL is invalid");
        }

        public async Task<IOperationResult<SimpleDataTableEpgEntries?>> GetFullEpgAsync(LiveStream liveStream)
        {
            var ids = new ActionIdentifiers
            {
                sid = liveStream.sid,
            };
            string? url = GetApiUrl(_profile.UrlFormat[nameof(GetFullEpgAsync)], ids);
            if (!string.IsNullOrEmpty(url))
            {
                var value = await GetAsync<SimpleDataTableEpgEntries>(url);
                return new SuccessResult<SimpleDataTableEpgEntries?>(value);
            }
            return new ErrorResult<SimpleDataTableEpgEntries?>($"{nameof(GetFullEpgAsync)}: URL is invalid");
        }

        public async Task<IOperationResult> GetXmlTvAsync(
            Func<Stream, CancellationToken, Task> readAsync,
            CancellationToken cancellationToken = default)
        {
            string? url = GetApiUrl(_profile.UrlFormat[nameof(GetXmlTvAsync)]);
            if (string.IsNullOrWhiteSpace(url))
            {
                return new ErrorResult($"{nameof(GetXmlTvAsync)}: URL is invalid");
            }

            try
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, url);
                    request.Version = HttpVersion.Version11;
                    request.VersionPolicy = HttpVersionPolicy.RequestVersionExact;
                    request.Headers.Accept.Clear();
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/xml", 0.9));
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*", 0.8));
                    request.Headers.AcceptEncoding.Clear();
                    request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("identity"));
                    request.Headers.ConnectionClose = true;

                    using var response = await _httpClient.SendAsync(
                        request,
                        HttpCompletionOption.ResponseHeadersRead,
                        cancellationToken);

                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogWarning("XMLTV HTTP {Status}", (int)response.StatusCode);
                        throw new HttpRequestException(
                            $"XMLTV request failed with HTTP {(int)response.StatusCode}");
                    }

                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    await readAsync(stream, cancellationToken);

                    return new SuccessResult();
                }
                catch (Exception ex) when (_enablePuppeteerFallback && !cancellationToken.IsCancellationRequested)
                {
                    _logger.LogInformation(ex, "XMLTV HttpClient request failed; falling back to Chromium");
                }

                await _lock.WaitAsync(cancellationToken);
                try
                {
                    var content = await GetTextViaPuppeteerOnceAsync(
                        url,
                        XmlTvPuppeteerTimeoutMilliseconds);
                    await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
                    await readAsync(stream, cancellationToken);
                }
                finally
                {
                    _lock.Release();
                }

                return new SuccessResult();
            }
            catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
            {
                return new FailureResult("XMLTV request was cancelled", ex);
            }
            catch (Exception ex)
            {
                return new FailureResult(ex);
            }
        }

        // =========================
        // Browser discovery (Edge/Chrome/Brave)
        // =========================

        private static class BrowserExecutableLocator
        {
            public static string? Find()
            {
                foreach (var p in EdgePaths())
                {
                    if (File.Exists(p))
                    {
                        return p;
                    }
                }

                foreach (var p in ChromePaths())
                {
                    if (File.Exists(p))
                    {
                        return p;
                    }
                }

                foreach (var p in BravePaths())
                {
                    if (File.Exists(p))
                    {
                        return p;
                    }
                }

                return FindFromAppPaths("msedge.exe")
                    ?? FindFromAppPaths("chrome.exe")
                    ?? FindFromAppPaths("brave.exe");
            }

            private static string? FindFromAppPaths(string exe)
            {
                using var k =
                    Registry.LocalMachine.OpenSubKey(
                        $@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{exe}") ??
                    Registry.CurrentUser.OpenSubKey(
                        $@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{exe}");

                var val = k?.GetValue("") as string;
                return !string.IsNullOrWhiteSpace(val) && File.Exists(val) ? val : null;
            }

            private static string[] EdgePaths() =>
            [
                Environment.ExpandEnvironmentVariables(
                    @"%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe"),
                Environment.ExpandEnvironmentVariables(
                    @"%ProgramFiles%\Microsoft\Edge\Application\msedge.exe"),
            ];

            private static string[] ChromePaths() =>
            [
                Environment.ExpandEnvironmentVariables(
                    @"%ProgramFiles%\Google\Chrome\Application\chrome.exe"),
                Environment.ExpandEnvironmentVariables(
                    @"%ProgramFiles(x86)%\Google\Chrome\Application\chrome.exe"),
                Environment.ExpandEnvironmentVariables(
                    @"%LocalAppData%\Google\Chrome\Application\chrome.exe"),
            ];

            private static string[] BravePaths() =>
            [
                Environment.ExpandEnvironmentVariables(
                    @"%ProgramFiles%\BraveSoftware\Brave-Browser\Application\brave.exe"),
                Environment.ExpandEnvironmentVariables(
                    @"%ProgramFiles(x86)%\BraveSoftware\Brave-Browser\Application\brave.exe"),
                Environment.ExpandEnvironmentVariables(
                    @"%LocalAppData%\BraveSoftware\Brave-Browser\Application\brave.exe"),
            ];
        }
    }
}
