// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Globalization;
using WinIPTV.Domain;

namespace WinIPTV.Services
{
    public sealed record PlaybackStreamContext(
        string? StreamName,
        long? StreamId,
        string OutputFolderName = PlaybackStreamContext.LiveOutputFolderName,
        bool IsFiniteStream = false,
        double? DurationSeconds = null,
        double StartPositionSeconds = 0,
        string? ReturnUrl = null,
        string? BackButtonLabel = null,
        string? NextItemUrl = null,
        string? NextItemTitle = null)
    {
        public const string LiveOutputFolderName = "live";
        public const string MovieOutputFolderName = "movie";
        public const string SeriesEpisodeOutputFolderName = "series";

        public static readonly PlaybackStreamContext Unknown = new(null, null);

        public static PlaybackStreamContext? From(LiveStream? stream)
        {
            if (stream is null)
            {
                return null;
            }

            return new(
                string.IsNullOrWhiteSpace(stream.Name) ? null : stream.Name,
                stream.StreamId > 0 ? stream.StreamId : null,
                LiveOutputFolderName,
                IsFiniteStream: false,
                DurationSeconds: null,
                StartPositionSeconds: 0);
        }

        public static PlaybackStreamContext? From(VodStream? stream)
        {
            if (stream is null)
            {
                return null;
            }

            return new(
                string.IsNullOrWhiteSpace(stream.Name) ? null : stream.Name,
                stream.StreamId > 0 ? stream.StreamId : null,
                MovieOutputFolderName,
                IsFiniteStream: true,
                DurationSeconds: stream.DurationSeconds,
                StartPositionSeconds: Math.Max(0, stream.ResumePositionSeconds),
                ReturnUrl: stream.Id > 0 ? $"/movies/{stream.Id}" : "/movies",
                BackButtonLabel: "Back to movie");
        }

        public static PlaybackStreamContext? From(EpisodeStream? episode, int seriesItemId, int seasonNumber)
        {
            if (episode is null)
            {
                return null;
            }

            return new(
                string.IsNullOrWhiteSpace(episode.Title) ? null : episode.Title,
                long.TryParse(episode.EpisodeId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var episodeId)
                    ? episodeId
                    : null,
                SeriesEpisodeOutputFolderName,
                IsFiniteStream: true,
                DurationSeconds: episode.Info?.DurationSeconds,
                StartPositionSeconds: 0,
                ReturnUrl: seriesItemId > 0 ? $"/series/{seriesItemId}" : "/series",
                BackButtonLabel: "Back to series");
        }

        public string StreamNameForLog =>
            string.IsNullOrWhiteSpace(StreamName) ? "(unknown)" : StreamName;

        public string StreamIdForLog =>
            StreamId?.ToString(CultureInfo.InvariantCulture) ?? "n/a";
    }
}
