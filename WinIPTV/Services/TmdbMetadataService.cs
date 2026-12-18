// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public sealed class TmdbMetadataService : ITmdbMetadataService, IDisposable
    {
        private const int MaxCredits = 24;
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly AppSettings _appSettings;
        private readonly AppState _appState;
        private readonly IImageCacheService _imageCacheService;
        private readonly ILogger<TmdbMetadataService> _logger;
        private readonly HttpClient _httpClient = new();

        public TmdbMetadataService(
            AppSettings appSettings,
            AppState appState,
            IImageCacheService imageCacheService,
            ILogger<TmdbMetadataService> logger)
        {
            _appSettings = appSettings;
            _appState = appState;
            _imageCacheService = imageCacheService;
            _logger = logger;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_appState.Preferences?.TmdbApiKey);

        public async Task<TmdbMovieMetadata?> GetMovieMetadataAsync(
            string movieTitle,
            string? releaseYear,
            IReadOnlyList<VodCredit> providerCredits,
            int? tmdbMovieId = null,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured || string.IsNullOrWhiteSpace(movieTitle))
            {
                return null;
            }

            try
            {
                var details = await GetResolvedMovieDetailsAsync(movieTitle, releaseYear, tmdbMovieId, cancellationToken);
                if (details is null)
                {
                    return null;
                }

                var tmdbCredits = BuildTmdbCredits(details.Credits);
                var credits = await MergeCreditsAsync(providerCredits, tmdbCredits, cancellationToken);
                var backdropUrl = await CacheTmdbImageAsync(
                    $"movie:{details.Id}:{details.BackdropPath}",
                    "backdrops",
                    BuildImageUrl(details.BackdropPath, _appSettings.Metadata.Tmdb.BackdropImageSize),
                    cancellationToken);
                var clearLogoPath = SelectLogoPath(details.Images?.Logos);
                var clearLogoUrl = await CacheTmdbImageAsync(
                    $"movie:{details.Id}:{clearLogoPath}",
                    "logos",
                    BuildImageUrl(clearLogoPath, _appSettings.Metadata.Tmdb.LogoImageSize),
                    cancellationToken);

                return new TmdbMovieMetadata(
                    details.Title,
                    details.Overview,
                    backdropUrl,
                    clearLogoUrl,
                    BuildTrailerUrl(details.Videos?.Results),
                    details.VoteAverage > 0 ? details.VoteAverage : null,
                    SelectCertification(details.ReleaseDates?.Results),
                    GetReleaseYear(details.ReleaseDate),
                    BuildGenreText(details.Genres),
                    details.Runtime > 0 ? details.Runtime : null,
                    credits);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogDebug(ex, "TMDb movie metadata enrichment failed for movie {MovieTitle}", movieTitle);
                return null;
            }
        }

        public async Task<IReadOnlyList<VodCredit>> EnrichCreditsAsync(
            string movieTitle,
            string? releaseYear,
            IReadOnlyList<VodCredit> credits,
            int? tmdbMovieId = null,
            CancellationToken cancellationToken = default)
        {
            var metadata = await GetMovieMetadataAsync(movieTitle, releaseYear, credits, tmdbMovieId, cancellationToken);
            return metadata?.Credits ?? credits;
        }

        public async Task<TmdbTvMetadata?> GetTvSeriesMetadataAsync(
            string seriesTitle,
            string? firstAirYear,
            IReadOnlyList<VodCredit> providerCredits,
            int? tmdbSeriesId = null,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured || string.IsNullOrWhiteSpace(seriesTitle))
            {
                return null;
            }

            try
            {
                var details = await GetResolvedTvDetailsAsync(seriesTitle, firstAirYear, tmdbSeriesId, cancellationToken);
                if (details is null)
                {
                    return null;
                }

                var tmdbCredits = BuildTmdbCredits(details.AggregateCredits ?? details.Credits);
                var credits = await MergeCreditsAsync(providerCredits, tmdbCredits, cancellationToken);
                var posterUrl = await CacheTmdbImageAsync(
                    $"tv:{details.Id}:{details.PosterPath}",
                    "posters",
                    BuildImageUrl(details.PosterPath, "w500"),
                    cancellationToken);
                var backdropUrl = await CacheTmdbImageAsync(
                    $"tv:{details.Id}:{details.BackdropPath}",
                    "backdrops",
                    BuildImageUrl(details.BackdropPath, _appSettings.Metadata.Tmdb.BackdropImageSize),
                    cancellationToken);
                var clearLogoPath = SelectLogoPath(details.Images?.Logos);
                var clearLogoUrl = await CacheTmdbImageAsync(
                    $"tv:{details.Id}:{clearLogoPath}",
                    "logos",
                    BuildImageUrl(clearLogoPath, _appSettings.Metadata.Tmdb.LogoImageSize),
                    cancellationToken);

                return new TmdbTvMetadata(
                    details.Id,
                    details.Name,
                    details.Overview,
                    posterUrl,
                    backdropUrl,
                    clearLogoUrl,
                    BuildTrailerUrl(details.Videos?.Results),
                    details.VoteAverage > 0 ? details.VoteAverage : null,
                    SelectTvCertification(details.ContentRatings?.Results),
                    GetReleaseYear(details.FirstAirDate),
                    BuildGenreText(details.Genres),
                    credits);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogDebug(ex, "TMDb TV metadata enrichment failed for series {SeriesTitle}", seriesTitle);
                return null;
            }
        }

        public async Task<TmdbTvSeasonMetadata?> GetTvSeasonMetadataAsync(
            int tmdbSeriesId,
            int seasonNumber,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured || tmdbSeriesId <= 0 || seasonNumber <= 0)
            {
                return null;
            }

            try
            {
                var season = await GetTvSeasonDetailsAsync(tmdbSeriesId, seasonNumber, cancellationToken);
                if (season is null)
                {
                    return null;
                }

                var episodes = new Dictionary<int, TmdbTvEpisodeMetadata>();
                foreach (var episode in season.Episodes.Where(episode => episode.EpisodeNumber > 0))
                {
                    var stillUrl = await CacheTmdbImageAsync(
                        $"tv:{tmdbSeriesId}:season:{seasonNumber}:episode:{episode.EpisodeNumber}:{episode.StillPath}",
                        "episode-stills",
                        BuildImageUrl(episode.StillPath, "w500"),
                        cancellationToken);

                    episodes[episode.EpisodeNumber] = new TmdbTvEpisodeMetadata(
                        episode.EpisodeNumber,
                        episode.Name,
                        episode.Overview,
                        episode.AirDate,
                        episode.Runtime > 0 ? episode.Runtime : null,
                        stillUrl,
                        []);
                }

                return new TmdbTvSeasonMetadata(seasonNumber, episodes);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogDebug(ex, "TMDb TV season metadata enrichment failed for series {SeriesId} season {SeasonNumber}", tmdbSeriesId, seasonNumber);
                return null;
            }
        }

        public async Task<TmdbTvEpisodeMetadata?> GetTvEpisodeMetadataAsync(
            int tmdbSeriesId,
            int seasonNumber,
            int episodeNumber,
            IReadOnlyList<VodCredit> providerCredits,
            CancellationToken cancellationToken = default)
        {
            if (!IsConfigured || tmdbSeriesId <= 0 || seasonNumber <= 0 || episodeNumber <= 0)
            {
                return null;
            }

            try
            {
                var episode = await GetTvEpisodeDetailsAsync(tmdbSeriesId, seasonNumber, episodeNumber, cancellationToken);
                if (episode is null)
                {
                    return null;
                }

                var stillUrl = await CacheTmdbImageAsync(
                    $"tv:{tmdbSeriesId}:season:{seasonNumber}:episode:{episodeNumber}:{episode.StillPath}",
                    "episode-stills",
                    BuildImageUrl(episode.StillPath, "w500"),
                    cancellationToken);
                var tmdbCredits = BuildTmdbCredits(
                    new TmdbCreditsResponse
                    {
                        Cast = episode.GuestStars,
                        Crew = episode.Crew
                    });
                var credits = await MergeCreditsAsync(providerCredits, tmdbCredits, cancellationToken);

                return new TmdbTvEpisodeMetadata(
                    episode.EpisodeNumber,
                    episode.Name,
                    episode.Overview,
                    episode.AirDate,
                    episode.Runtime > 0 ? episode.Runtime : null,
                    stillUrl,
                    credits);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogDebug(
                    ex,
                    "TMDb TV episode metadata enrichment failed for series {SeriesId} S{SeasonNumber}E{EpisodeNumber}",
                    tmdbSeriesId,
                    seasonNumber,
                    episodeNumber);
                return null;
            }
        }

        private async Task<TmdbMovieDetailsResponse?> GetResolvedMovieDetailsAsync(
            string movieTitle,
            string? releaseYear,
            int? tmdbMovieId,
            CancellationToken cancellationToken)
        {
            if (tmdbMovieId is > 0)
            {
                var details = await GetMovieDetailsAsync(tmdbMovieId.Value, cancellationToken);
                if (details is not null)
                {
                    return details;
                }
            }

            var foundMovieId = await FindMovieIdAsync(movieTitle, releaseYear, cancellationToken);
            return foundMovieId is null
                ? null
                : await GetMovieDetailsAsync(foundMovieId.Value, cancellationToken);
        }

        private async Task<TmdbTvDetailsResponse?> GetResolvedTvDetailsAsync(
            string seriesTitle,
            string? firstAirYear,
            int? tmdbSeriesId,
            CancellationToken cancellationToken)
        {
            if (tmdbSeriesId is > 0)
            {
                var details = await GetTvDetailsAsync(tmdbSeriesId.Value, cancellationToken);
                if (details is not null)
                {
                    return details;
                }
            }

            var foundSeriesId = await FindTvSeriesIdAsync(seriesTitle, firstAirYear, cancellationToken);
            return foundSeriesId is null
                ? null
                : await GetTvDetailsAsync(foundSeriesId.Value, cancellationToken);
        }

        private async Task<int?> FindMovieIdAsync(
            string movieTitle,
            string? releaseYear,
            CancellationToken cancellationToken)
        {
            var normalizedReleaseYear = NormalizeReleaseYear(releaseYear);
            var originalTitle = movieTitle.Trim();
            var cleanedTitle = CleanMovieTitle(originalTitle, normalizedReleaseYear);
            if (string.IsNullOrWhiteSpace(originalTitle) && string.IsNullOrWhiteSpace(cleanedTitle))
            {
                return null;
            }

            var attempts = new[]
            {
                new TmdbSearchAttempt(cleanedTitle, normalizedReleaseYear),
                new TmdbSearchAttempt(originalTitle, normalizedReleaseYear),
                new TmdbSearchAttempt(originalTitle, null),
                new TmdbSearchAttempt(cleanedTitle, null)
            }
            .Where(attempt => !string.IsNullOrWhiteSpace(attempt.Title))
            .Distinct()
            .ToList();

            foreach (var attempt in attempts)
            {
                var first = await SearchMovieAsync(attempt, cancellationToken);
                if (first is not null)
                {
                    return first.Id;
                }
            }

            return null;
        }

        private async Task<int?> FindTvSeriesIdAsync(
            string seriesTitle,
            string? firstAirYear,
            CancellationToken cancellationToken)
        {
            var normalizedFirstAirYear = NormalizeReleaseYear(firstAirYear);
            var originalTitle = seriesTitle.Trim();
            var cleanedTitle = CleanMovieTitle(originalTitle, normalizedFirstAirYear);
            if (string.IsNullOrWhiteSpace(originalTitle) && string.IsNullOrWhiteSpace(cleanedTitle))
            {
                return null;
            }

            var attempts = new[]
            {
                new TmdbSearchAttempt(cleanedTitle, normalizedFirstAirYear),
                new TmdbSearchAttempt(originalTitle, normalizedFirstAirYear),
                new TmdbSearchAttempt(originalTitle, null),
                new TmdbSearchAttempt(cleanedTitle, null)
            }
            .Where(attempt => !string.IsNullOrWhiteSpace(attempt.Title))
            .Distinct()
            .ToList();

            foreach (var attempt in attempts)
            {
                var first = await SearchTvAsync(attempt, cancellationToken);
                if (first is not null)
                {
                    return first.Id;
                }
            }

            return null;
        }

        private async Task<TmdbSearchResult?> SearchMovieAsync(
            TmdbSearchAttempt attempt,
            CancellationToken cancellationToken)
        {
            var url = BuildApiUrl(
                "search/movie",
                ("query", attempt.Title),
                ("year", attempt.ReleaseYear));
            var response = await GetJsonAsync<TmdbSearchResponse>(url, cancellationToken);
            return response?.Results
                .Select(result => new { Result = result, Score = GetSearchScore(result, attempt) })
                .Where(candidate => candidate.Score > 0)
                .OrderByDescending(candidate => candidate.Score)
                .ThenByDescending(candidate => candidate.Result.Popularity)
                .Select(candidate => candidate.Result)
                .FirstOrDefault();
        }

        private async Task<TmdbSearchResult?> SearchTvAsync(
            TmdbSearchAttempt attempt,
            CancellationToken cancellationToken)
        {
            var url = BuildApiUrl(
                "search/tv",
                ("query", attempt.Title),
                ("first_air_date_year", attempt.ReleaseYear));
            var response = await GetJsonAsync<TmdbSearchResponse>(url, cancellationToken);
            return response?.Results
                .Select(result => new { Result = result, Score = GetSearchScore(result, attempt) })
                .Where(candidate => candidate.Score > 0)
                .OrderByDescending(candidate => candidate.Score)
                .ThenByDescending(candidate => candidate.Result.Popularity)
                .Select(candidate => candidate.Result)
                .FirstOrDefault();
        }

        private static int GetSearchScore(TmdbSearchResult result, TmdbSearchAttempt attempt)
        {
            if (!IsTitleMatch(result, attempt.Title))
            {
                return 0;
            }

            if (string.IsNullOrWhiteSpace(attempt.ReleaseYear))
            {
                return 10;
            }

            var yearDistance = GetReleaseYearDistance(result, attempt.ReleaseYear);
            return yearDistance switch
            {
                0 => 30,
                1 => 20,
                _ => 0
            };
        }

        private async Task<TmdbMovieDetailsResponse?> GetMovieDetailsAsync(
            int tmdbMovieId,
            CancellationToken cancellationToken)
        {
            var url = BuildApiUrl(
                $"movie/{tmdbMovieId}",
                ("append_to_response", "credits,videos,images,release_dates"),
                ("include_image_language", "en,null"));
            return await GetJsonAsync<TmdbMovieDetailsResponse>(url, cancellationToken);
        }

        private async Task<TmdbTvDetailsResponse?> GetTvDetailsAsync(
            int tmdbSeriesId,
            CancellationToken cancellationToken)
        {
            var url = BuildApiUrl(
                $"tv/{tmdbSeriesId}",
                ("append_to_response", "aggregate_credits,credits,videos,images,content_ratings"),
                ("include_image_language", "en,null"));
            return await GetJsonAsync<TmdbTvDetailsResponse>(url, cancellationToken);
        }

        private async Task<TmdbTvSeasonDetailsResponse?> GetTvSeasonDetailsAsync(
            int tmdbSeriesId,
            int seasonNumber,
            CancellationToken cancellationToken)
        {
            var url = BuildApiUrl($"tv/{tmdbSeriesId}/season/{seasonNumber}");
            return await GetJsonAsync<TmdbTvSeasonDetailsResponse>(url, cancellationToken);
        }

        private async Task<TmdbTvEpisodeDetailsResponse?> GetTvEpisodeDetailsAsync(
            int tmdbSeriesId,
            int seasonNumber,
            int episodeNumber,
            CancellationToken cancellationToken)
        {
            var url = BuildApiUrl($"tv/{tmdbSeriesId}/season/{seasonNumber}/episode/{episodeNumber}");
            return await GetJsonAsync<TmdbTvEpisodeDetailsResponse>(url, cancellationToken);
        }

        private static List<TmdbCredit> BuildTmdbCredits(TmdbCreditsResponse? credits)
        {
            if (credits is null)
            {
                return [];
            }

            return credits.Cast
                .OrderBy(cast => cast.Order)
                .Select(cast => new TmdbCredit(cast.Id, cast.Name, cast.Character, cast.ProfilePath))
                .Concat(credits.Crew.Select(crew => new TmdbCredit(crew.Id, crew.Name, crew.Job, crew.ProfilePath)))
                .Where(credit => !string.IsNullOrWhiteSpace(credit.Name))
                .ToList();
        }

        private async Task<IReadOnlyList<VodCredit>> MergeCreditsAsync(
            IReadOnlyList<VodCredit> providerCredits,
            IReadOnlyList<TmdbCredit> tmdbCredits,
            CancellationToken cancellationToken)
        {
            if (tmdbCredits.Count == 0)
            {
                return providerCredits;
            }

            var tmdbByName = tmdbCredits
                .GroupBy(credit => NormalizeName(credit.Name), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
            var merged = new List<VodCredit>(MaxCredits);
            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var credit in providerCredits)
            {
                if (string.IsNullOrWhiteSpace(credit.Name)
                    || !seenNames.Add(NormalizeName(credit.Name)))
                {
                    continue;
                }

                var enriched = credit;
                if (tmdbByName.TryGetValue(NormalizeName(credit.Name), out var tmdbCredit))
                {
                    enriched = await EnrichCreditAsync(credit, tmdbCredit, cancellationToken);
                }

                merged.Add(enriched);
                if (merged.Count >= MaxCredits)
                {
                    return merged;
                }
            }

            foreach (var tmdbCredit in tmdbCredits)
            {
                if (!seenNames.Add(NormalizeName(tmdbCredit.Name)))
                {
                    continue;
                }

                merged.Add(await EnrichCreditAsync(
                    new VodCredit(tmdbCredit.Name, tmdbCredit.Role, null),
                    tmdbCredit,
                    cancellationToken));
                if (merged.Count >= MaxCredits)
                {
                    break;
                }
            }

            return merged;
        }

        private async Task<VodCredit> EnrichCreditAsync(
            VodCredit credit,
            TmdbCredit tmdbCredit,
            CancellationToken cancellationToken)
        {
            var imageUrl = credit.ImageUrl;
            if (string.IsNullOrWhiteSpace(imageUrl)
                && !string.IsNullOrWhiteSpace(tmdbCredit.ProfilePath))
            {
                var remoteUrl = BuildImageUrl(tmdbCredit.ProfilePath, _appSettings.Metadata.Tmdb.ProfileImageSize);
                imageUrl = await CacheTmdbImageAsync(
                    $"person:{tmdbCredit.Id}:{tmdbCredit.ProfilePath}",
                    "people",
                    remoteUrl,
                    cancellationToken);
            }

            return credit with
            {
                Role = FirstNonEmpty(credit.Role, tmdbCredit.Role),
                ImageUrl = imageUrl
            };
        }

        private async Task<T?> GetJsonAsync<T>(string url, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogDebug("TMDb request returned HTTP {StatusCode}", (int)response.StatusCode);
                return default;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
        }

        private string BuildApiUrl(string path, params (string Name, string? Value)[] query)
        {
            var apiBase = _appSettings.Metadata.Tmdb.ApiBaseUrl.TrimEnd('/');
            var builder = new UriBuilder($"{apiBase}/{path.TrimStart('/')}");
            var parts = new List<string>
            {
                $"api_key={WebUtility.UrlEncode(_appState.Preferences?.TmdbApiKey)}"
            };

            foreach (var (name, value) in query)
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    parts.Add($"{WebUtility.UrlEncode(name)}={WebUtility.UrlEncode(value)}");
                }
            }

            builder.Query = string.Join("&", parts);
            return builder.Uri.ToString();
        }

        private string BuildImageUrl(string? imagePath, string imageSize)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
            {
                return string.Empty;
            }

            var imageBaseUrl = _appSettings.Metadata.Tmdb.ImageBaseUrl.TrimEnd('/');
            var normalizedImageSize = string.IsNullOrWhiteSpace(imageSize)
                ? "w500"
                : imageSize.Trim('/');
            return $"{imageBaseUrl}/{normalizedImageSize}/{imagePath.TrimStart('/')}";
        }

        private async Task<string?> CacheTmdbImageAsync(
            string sourceKey,
            string imageType,
            string imageUrl,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sourceKey)
                || string.IsNullOrWhiteSpace(imageType)
                || string.IsNullOrWhiteSpace(imageUrl))
            {
                return null;
            }

            var cachedUrl = await _imageCacheService.GetOrCacheImageAsync(
                "tmdb",
                sourceKey,
                imageType,
                imageUrl,
                cancellationToken);
            return cachedUrl ?? imageUrl;
        }

        private static int? GetReleaseYearDistance(TmdbSearchResult result, string releaseYear)
        {
            var releaseDate = FirstNonEmpty(result.ReleaseDate, result.FirstAirDate);
            if (string.IsNullOrWhiteSpace(releaseDate)
                || releaseDate.Length < 4
                || !int.TryParse(releaseDate[..4], out var resultYear)
                || !int.TryParse(releaseYear, out var expectedYear))
            {
                return null;
            }

            return Math.Abs(resultYear - expectedYear);
        }

        private static bool IsTitleMatch(TmdbSearchResult result, string title) =>
            string.Equals(NormalizeTitle(result.Title), NormalizeTitle(title), StringComparison.OrdinalIgnoreCase)
            || string.Equals(NormalizeTitle(result.OriginalTitle), NormalizeTitle(title), StringComparison.OrdinalIgnoreCase)
            || string.Equals(NormalizeTitle(result.Name), NormalizeTitle(title), StringComparison.OrdinalIgnoreCase)
            || string.Equals(NormalizeTitle(result.OriginalName), NormalizeTitle(title), StringComparison.OrdinalIgnoreCase);

        private static string CleanMovieTitle(string title, string? releaseYear)
        {
            var cleaned = title.Trim();
            if (!string.IsNullOrWhiteSpace(releaseYear) && releaseYear.Length >= 4)
            {
                var year = releaseYear[..4];
                foreach (var suffix in new[] { $" - {year}", $" ({year})", $" [{year}]", $" {year}" })
                {
                    if (cleaned.EndsWith(suffix, StringComparison.Ordinal))
                    {
                        cleaned = cleaned[..^suffix.Length].Trim();
                        break;
                    }
                }
            }

            return cleaned;
        }

        private static string? NormalizeReleaseYear(string? releaseYear)
        {
            if (string.IsNullOrWhiteSpace(releaseYear))
            {
                return null;
            }

            var value = releaseYear.Trim();
            if (value.Length < 4 || !value[..4].All(char.IsDigit))
            {
                return null;
            }

            var year = int.Parse(value[..4]);
            return year >= 1888 && year <= DateTime.Now.Year + 2
                ? value[..4]
                : null;
        }

        private static string NormalizeTitle(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return string.Empty;
            }

            return System.Text.RegularExpressions.Regex.Replace(title.Trim(), @"[\s\p{P}]+", " ").Trim();
        }

        private static string NormalizeName(string value) =>
            value.Trim().ToLowerInvariant();

        private static string? FirstNonEmpty(params string?[] values) =>
            values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

        private static string? GetReleaseYear(string? releaseDate)
        {
            if (string.IsNullOrWhiteSpace(releaseDate) || releaseDate.Length < 4)
            {
                return null;
            }

            return releaseDate[..4];
        }

        private static string? BuildGenreText(IReadOnlyList<TmdbGenre>? genres)
        {
            if (genres is null || genres.Count == 0)
            {
                return null;
            }

            var genreText = string.Join(
                ", ",
                genres
                    .Select(genre => genre.Name)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.OrdinalIgnoreCase));
            return string.IsNullOrWhiteSpace(genreText) ? null : genreText;
        }

        private static string? SelectLogoPath(IReadOnlyList<TmdbImage>? logos)
        {
            if (logos is null || logos.Count == 0)
            {
                return null;
            }

            return logos
                .OrderByDescending(logo => string.Equals(logo.Iso6391, "en", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(logo => string.IsNullOrWhiteSpace(logo.Iso6391))
                .ThenByDescending(logo => logo.VoteAverage)
                .ThenByDescending(logo => logo.Width)
                .Select(logo => logo.FilePath)
                .FirstOrDefault(path => !string.IsNullOrWhiteSpace(path));
        }

        private static string? BuildTrailerUrl(IReadOnlyList<TmdbVideo>? videos)
        {
            if (videos is null || videos.Count == 0)
            {
                return null;
            }

            var trailer = videos
                .Where(video => string.Equals(video.Site, "YouTube", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(video.Key))
                .OrderByDescending(video => string.Equals(video.Type, "Trailer", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(video => video.Official)
                .ThenByDescending(video => video.PublishedAt)
                .FirstOrDefault();

            return string.IsNullOrWhiteSpace(trailer?.Key)
                ? null
                : $"https://www.youtube.com/watch?v={WebUtility.UrlEncode(trailer.Key)}";
        }

        private static string? SelectCertification(IReadOnlyList<TmdbReleaseDateRegion>? regions)
        {
            if (regions is null || regions.Count == 0)
            {
                return null;
            }

            foreach (var countryCode in new[] { "US", "GB" })
            {
                var certification = FindCertification(regions, countryCode);
                if (!string.IsNullOrWhiteSpace(certification))
                {
                    return certification;
                }
            }

            return regions
                .SelectMany(region => region.ReleaseDates)
                .Select(releaseDate => releaseDate.Certification)
                .FirstOrDefault(certification => !string.IsNullOrWhiteSpace(certification));
        }

        private static string? SelectTvCertification(IReadOnlyList<TmdbContentRatingRegion>? regions)
        {
            if (regions is null || regions.Count == 0)
            {
                return null;
            }

            foreach (var countryCode in new[] { "US", "GB" })
            {
                var rating = regions
                    .Where(region => string.Equals(region.Iso31661, countryCode, StringComparison.OrdinalIgnoreCase))
                    .Select(region => region.Rating)
                    .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
                if (!string.IsNullOrWhiteSpace(rating))
                {
                    return rating;
                }
            }

            return regions
                .Select(region => region.Rating)
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
        }

        private static string? FindCertification(
            IReadOnlyList<TmdbReleaseDateRegion> regions,
            string countryCode) =>
            regions
                .Where(region => string.Equals(region.Iso31661, countryCode, StringComparison.OrdinalIgnoreCase))
                .SelectMany(region => region.ReleaseDates)
                .OrderBy(releaseDate => releaseDate.Type == 3 ? 0 : 1)
                .Select(releaseDate => releaseDate.Certification)
                .FirstOrDefault(certification => !string.IsNullOrWhiteSpace(certification));

        public void Dispose()
        {
            _httpClient.Dispose();
        }

        private sealed record TmdbCredit(int Id, string Name, string? Role, string? ProfilePath);

        private sealed record TmdbSearchAttempt(string Title, string? ReleaseYear);

        private sealed class TmdbSearchResponse
        {
            [JsonPropertyName("results")]
            public List<TmdbSearchResult> Results { get; set; } = [];
        }

        private sealed class TmdbSearchResult
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("title")]
            public string? Title { get; set; }

            [JsonPropertyName("original_title")]
            public string? OriginalTitle { get; set; }

            [JsonPropertyName("release_date")]
            public string? ReleaseDate { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("original_name")]
            public string? OriginalName { get; set; }

            [JsonPropertyName("first_air_date")]
            public string? FirstAirDate { get; set; }

            [JsonPropertyName("popularity")]
            public double Popularity { get; set; }
        }

        private sealed class TmdbCreditsResponse
        {
            [JsonPropertyName("cast")]
            public List<TmdbPersonCredit> Cast { get; set; } = [];

            [JsonPropertyName("crew")]
            public List<TmdbPersonCredit> Crew { get; set; } = [];
        }

        private sealed class TmdbPersonCredit
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("name")]
            public string Name { get; set; } = string.Empty;

            [JsonPropertyName("profile_path")]
            public string? ProfilePath { get; set; }

            [JsonPropertyName("character")]
            public string? Character { get; set; }

            [JsonPropertyName("job")]
            public string? Job { get; set; }

            [JsonPropertyName("order")]
            public int Order { get; set; }
        }

        private sealed class TmdbMovieDetailsResponse
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("title")]
            public string? Title { get; set; }

            [JsonPropertyName("overview")]
            public string? Overview { get; set; }

            [JsonPropertyName("release_date")]
            public string? ReleaseDate { get; set; }

            [JsonPropertyName("runtime")]
            public int? Runtime { get; set; }

            [JsonPropertyName("vote_average")]
            public double VoteAverage { get; set; }

            [JsonPropertyName("genres")]
            public List<TmdbGenre> Genres { get; set; } = [];

            [JsonPropertyName("backdrop_path")]
            public string? BackdropPath { get; set; }

            [JsonPropertyName("credits")]
            public TmdbCreditsResponse? Credits { get; set; }

            [JsonPropertyName("videos")]
            public TmdbVideosResponse? Videos { get; set; }

            [JsonPropertyName("images")]
            public TmdbImagesResponse? Images { get; set; }

            [JsonPropertyName("release_dates")]
            public TmdbReleaseDatesResponse? ReleaseDates { get; set; }
        }

        private sealed class TmdbTvDetailsResponse
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("original_name")]
            public string? OriginalName { get; set; }

            [JsonPropertyName("overview")]
            public string? Overview { get; set; }

            [JsonPropertyName("first_air_date")]
            public string? FirstAirDate { get; set; }

            [JsonPropertyName("vote_average")]
            public double VoteAverage { get; set; }

            [JsonPropertyName("genres")]
            public List<TmdbGenre> Genres { get; set; } = [];

            [JsonPropertyName("poster_path")]
            public string? PosterPath { get; set; }

            [JsonPropertyName("backdrop_path")]
            public string? BackdropPath { get; set; }

            [JsonPropertyName("aggregate_credits")]
            public TmdbCreditsResponse? AggregateCredits { get; set; }

            [JsonPropertyName("credits")]
            public TmdbCreditsResponse? Credits { get; set; }

            [JsonPropertyName("videos")]
            public TmdbVideosResponse? Videos { get; set; }

            [JsonPropertyName("images")]
            public TmdbImagesResponse? Images { get; set; }

            [JsonPropertyName("content_ratings")]
            public TmdbContentRatingsResponse? ContentRatings { get; set; }
        }

        private sealed class TmdbTvSeasonDetailsResponse
        {
            [JsonPropertyName("season_number")]
            public int SeasonNumber { get; set; }

            [JsonPropertyName("episodes")]
            public List<TmdbTvEpisodeResponse> Episodes { get; set; } = [];
        }

        private sealed class TmdbTvEpisodeResponse
        {
            [JsonPropertyName("episode_number")]
            public int EpisodeNumber { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("overview")]
            public string? Overview { get; set; }

            [JsonPropertyName("air_date")]
            public string? AirDate { get; set; }

            [JsonPropertyName("runtime")]
            public int? Runtime { get; set; }

            [JsonPropertyName("still_path")]
            public string? StillPath { get; set; }
        }

        private sealed class TmdbTvEpisodeDetailsResponse
        {
            [JsonPropertyName("episode_number")]
            public int EpisodeNumber { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("overview")]
            public string? Overview { get; set; }

            [JsonPropertyName("air_date")]
            public string? AirDate { get; set; }

            [JsonPropertyName("runtime")]
            public int? Runtime { get; set; }

            [JsonPropertyName("still_path")]
            public string? StillPath { get; set; }

            [JsonPropertyName("crew")]
            public List<TmdbPersonCredit> Crew { get; set; } = [];

            [JsonPropertyName("guest_stars")]
            public List<TmdbPersonCredit> GuestStars { get; set; } = [];
        }

        private sealed class TmdbVideosResponse
        {
            [JsonPropertyName("results")]
            public List<TmdbVideo> Results { get; set; } = [];
        }

        private sealed class TmdbVideo
        {
            [JsonPropertyName("key")]
            public string? Key { get; set; }

            [JsonPropertyName("site")]
            public string? Site { get; set; }

            [JsonPropertyName("type")]
            public string? Type { get; set; }

            [JsonPropertyName("official")]
            public bool Official { get; set; }

            [JsonPropertyName("published_at")]
            public DateTime? PublishedAt { get; set; }
        }

        private sealed class TmdbImagesResponse
        {
            [JsonPropertyName("logos")]
            public List<TmdbImage> Logos { get; set; } = [];
        }

        private sealed class TmdbImage
        {
            [JsonPropertyName("file_path")]
            public string? FilePath { get; set; }

            [JsonPropertyName("iso_639_1")]
            public string? Iso6391 { get; set; }

            [JsonPropertyName("vote_average")]
            public double VoteAverage { get; set; }

            [JsonPropertyName("width")]
            public int Width { get; set; }
        }

        private sealed class TmdbGenre
        {
            [JsonPropertyName("name")]
            public string? Name { get; set; }
        }

        private sealed class TmdbReleaseDatesResponse
        {
            [JsonPropertyName("results")]
            public List<TmdbReleaseDateRegion> Results { get; set; } = [];
        }

        private sealed class TmdbReleaseDateRegion
        {
            [JsonPropertyName("iso_3166_1")]
            public string? Iso31661 { get; set; }

            [JsonPropertyName("release_dates")]
            public List<TmdbReleaseDate> ReleaseDates { get; set; } = [];
        }

        private sealed class TmdbReleaseDate
        {
            [JsonPropertyName("certification")]
            public string? Certification { get; set; }

            [JsonPropertyName("type")]
            public int Type { get; set; }
        }

        private sealed class TmdbContentRatingsResponse
        {
            [JsonPropertyName("results")]
            public List<TmdbContentRatingRegion> Results { get; set; } = [];
        }

        private sealed class TmdbContentRatingRegion
        {
            [JsonPropertyName("iso_3166_1")]
            public string? Iso31661 { get; set; }

            [JsonPropertyName("rating")]
            public string? Rating { get; set; }
        }
    }
}
