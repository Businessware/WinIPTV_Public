// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public interface ITmdbMetadataService
    {
        bool IsConfigured { get; }

        Task<TmdbMovieMetadata?> GetMovieMetadataAsync(
            string movieTitle,
            string? releaseYear,
            IReadOnlyList<VodCredit> providerCredits,
            int? tmdbMovieId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<VodCredit>> EnrichCreditsAsync(
            string movieTitle,
            string? releaseYear,
            IReadOnlyList<VodCredit> credits,
            int? tmdbMovieId = null,
            CancellationToken cancellationToken = default);

        Task<TmdbTvMetadata?> GetTvSeriesMetadataAsync(
            string seriesTitle,
            string? firstAirYear,
            IReadOnlyList<VodCredit> providerCredits,
            int? tmdbSeriesId = null,
            CancellationToken cancellationToken = default);

        Task<TmdbTvSeasonMetadata?> GetTvSeasonMetadataAsync(
            int tmdbSeriesId,
            int seasonNumber,
            CancellationToken cancellationToken = default);

        Task<TmdbTvEpisodeMetadata?> GetTvEpisodeMetadataAsync(
            int tmdbSeriesId,
            int seasonNumber,
            int episodeNumber,
            IReadOnlyList<VodCredit> providerCredits,
            CancellationToken cancellationToken = default);
    }

    public sealed record TmdbMovieMetadata(
        string? Title,
        string? Overview,
        string? BackdropUrl,
        string? ClearLogoUrl,
        string? TrailerUrl,
        double? UserScore,
        string? Certification,
        string? ReleaseYear,
        string? GenreText,
        int? RuntimeMinutes,
        IReadOnlyList<VodCredit> Credits);

    public sealed record TmdbTvMetadata(
        int Id,
        string? Title,
        string? Overview,
        string? PosterUrl,
        string? BackdropUrl,
        string? ClearLogoUrl,
        string? TrailerUrl,
        double? UserScore,
        string? Certification,
        string? FirstAirYear,
        string? GenreText,
        IReadOnlyList<VodCredit> Credits);

    public sealed record TmdbTvSeasonMetadata(
        int SeasonNumber,
        IReadOnlyDictionary<int, TmdbTvEpisodeMetadata> Episodes);

    public sealed record TmdbTvEpisodeMetadata(
        int EpisodeNumber,
        string? Title,
        string? Overview,
        string? AirDate,
        int? RuntimeMinutes,
        string? StillUrl,
        IReadOnlyList<VodCredit> Credits);
}
