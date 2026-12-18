// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Text.Json.Serialization;

namespace WinIPTV.Domain;

public sealed class SeriesEpisode : Entity
{
    [JsonIgnore]
    public int IptvServiceAccountId { get; set; }

    [JsonIgnore]
    public int SeriesItemId { get; set; }

    public int SeriesId { get; set; }

    public int SeasonNumber { get; set; }

    public int EpisodeNumber { get; set; }

    public string EpisodeId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string ContainerExtension { get; set; } = string.Empty;

    public string? PosterUrl { get; set; }
}
