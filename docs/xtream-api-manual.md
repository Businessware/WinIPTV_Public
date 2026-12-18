# WinIPTV Xtream API Manual

This document combines the former Xtream API reference and v2 specification, and describes the JSON contract that **this WinIPTV application currently consumes**. It is an implementation guide, not an official Xtream Codes specification. Provider implementations vary in endpoint names, field types, null handling, and optional fields. The application accepts several common variations, but it does not support every field or behavior described by provider documentation found elsewhere.

The authoritative sources for this manual are the current request templates in `WinIPTV/WinIPTV.json`, the deserialization models under `WinIPTV/Domain/`, and the service code under `WinIPTV/Services/`. Update this document when those change.

## What the database column means here

The **Database use** column below distinguishes direct response data that is written to SQLite from fields used for UI or playback only. Some DTOs are also EF Core entities: response fields can be persisted directly, while app-managed properties are added separately. Database use is marked as:

- **Yes** — this API value is mapped to a persisted entity property.
- **Derived** — parsed or normalized into a persisted value, not stored verbatim.
- **No** — read for a transient result, used to build a URL or UI view, or ignored. An entity may still be stored while that particular response property is not.

## Request conventions and configured endpoints

The application sends HTTP GET requests. Provider URL patterns are configurable in `WinIPTV/WinIPTV.json`; below are the default patterns. `{serverurl}`, `{username}`, and `{password}` come from the selected account. Identifiers such as `{sid}`, `{seriesid}`, and `{stype}` are inserted for item-specific calls. Username and password are URL-encoded by the service.

| App operation | Default request pattern | JSON response model |
|---|---|---|
| Authenticate | `{serverurl}/player_api.php?username={username}&password={password}` | `AuthenticationResponse` object |
| Live categories | `player_api.php?...&action=get_live_categories` | array of category objects |
| VOD categories | `player_api.php?...&action=get_vod_categories` | array of category objects |
| Series categories | `player_api.php?...&action=get_series_categories` | array of category objects |
| Live streams | `player_api.php?...&action=get_live_streams` | array of live stream objects |
| VOD movies | `player_api.php?...&action=get_vod_streams` | array of VOD stream objects |
| Movie details | `player_api.php?...&action=get_vod_info&vod_id={sid}` | movie info object |
| Series list | `player_api.php?...&action=get_series` | array of series objects |
| Series details | `player_api.php?...&action=get_series_info&series_id={seriesid}` | series details object |
| Short EPG | `player_api.php?...&action=get_short_epg&stream_id={sid}` | object containing `epg_listings` array |
| Extended EPG | `player_api.php?...&action=get_simple_date_table&stream_id={sid}` | one EPG entry object in the current model |
| XMLTV EPG | `{serverurl}/xmltv.php?...` | XML, not JSON; documented separately below |

The exact templates are in `WinIPTV/WinIPTV.json`. For example, the configured extended EPG action is `get_simple_date_table`; providers may use the commonly seen spelling `get_simple_data_table` instead. Change the profile template for a provider that requires another path or action. Stream playback URLs are also configured there and are not JSON responses.

### General JSON handling

JSON property names are matched case-insensitively. The serializer allows numeric values to be read from strings for selected properties. `FlexibleStringConverter` accepts strings, numbers, and booleans as strings for properties that commonly vary by provider. These allowances are property-specific; they do not mean every number/string variation is accepted for every field. Unknown JSON fields are normally ignored, except for the extension-data objects described in the metadata sections.

## Authentication response

Expected top-level object (fields are optional unless the application requires them to authenticate):

```json
{
  "user_info": {
    "username": "account-name",
    "password": "provider-value",
    "message": "Account enabled",
    "auth": 1,
    "status": "Active",
    "exp_date": "1798761600",
    "is_trial": "0",
    "active_cons": "1",
    "created_at": "1700000000",
    "max_connections": "2",
    "allowed_output_formats": ["m3u8", "ts"]
  },
  "server_info": {
    "url": "provider.example",
    "port": "80",
    "https_port": "443",
    "server_protocol": "https",
    "rtmp_port": "25462",
    "timezone": "UTC",
    "timestamp_now": 1790000000,
    "time_now": "2026-09-21 00:00:00",
    "server_offset": "0",
    "process": true
  },
  "available_channels": [101, 102]
}
```

`user_info.auth` is the field used to decide authentication success; the app requires value `1`. `user_info.exp_date` is parsed as a Unix timestamp (seconds) and returned as the subscription expiry. The other shown values, including `status`, are deserialized but are not used to decide success or written to the database by this operation. The returned subscription summary uses the account's locally configured friendly name. The app does **not** use the response's username or password to replace the credentials saved in the account.

`server_info` and `available_channels` are modeled for compatibility but are not currently used by authentication logic. A provider response may omit them. `user_info.message` is required by the current DTO, but most other user fields are optional.

## Category responses

Each category endpoint returns a JSON array. All three category types use the same provider field names:

```json
[
  { "category_id": "12", "category_name": "News", "parent_id": 0 },
  { "category_id": 13, "category_name": "Sports", "parent_id": "0" }
]
```

| JSON field | Model property | Database use | Notes |
|---|---|---|---|
| `category_id` | `CategoryId` | Yes | String-normalized; numeric or string provider values are accepted. |
| `category_name` | `CategoryName` | Yes | String-normalized. |
| `parent_id` | `ParentId` | Yes | Nullable `long`; numeric strings are accepted. |

Category records are associated with the local IPTV account. The app also creates local synthetic categories such as All, Favorites, History, or Continue Watching; those are not provider response values. `StreamCount` and the `IsAll`/`IsFavorites`/related flags are app-computed and are not provider fields.

## Live stream list

`get_live_streams` returns an array. Common provider shape and WinIPTV field mapping:

```json
[
  {
    "num": 1,
    "name": "Example Channel",
    "stream_type": "live",
    "stream_id": "9000000012",
    "stream_icon": "https://provider.example/logo.png",
    "epg_channel_id": "example.channel",
    "added": "1700000000",
    "is_adult": "0",
    "category_id": "12",
    "category_ids": [12, "13"],
    "custom_sid": "custom-channel-id",
    "tv_archive": "1",
    "tv_archive_duration": 7,
    "direct_source": "",
    "container_extension": "ts"
  }
]
```

| JSON field | Model property | Database use | Notes |
|---|---|---|---|
| `stream_id` | `StreamId` (`long`) | Yes | Required identity for the account's live stream; numeric strings are accepted. |
| `name` | `Name` | Yes | Required channel name. |
| `stream_type` | `StreamType` | Yes | Defaults to `live` if omitted. |
| `stream_icon` | `StreamIcon` | Yes | Image URL; downloaded/cached image handling is separate. |
| `category_id` | `CategoryId` | Yes | Nullable string. |
| `category_ids` | `CategoryIds` (`List<long>`) | Yes | Stored as JSON text in SQLite; null/omitted data becomes an empty list. Numeric strings are accepted. |
| `epg_channel_id` | `EpgChannelId` | Yes | Used to match EPG data. |
| `num` | `Num` | Yes | Nullable numeric ordering value; numeric strings accepted. |
| `added` | `Added` | Yes | Kept as text; not converted into an app date here. |
| `is_adult` | `IsAdult` | Yes | Nullable integer; numeric strings accepted. |
| `custom_sid` | `CustomSid` | Yes | Optional provider identifier. |
| `tv_archive` | `TvArchive` | Yes | Nullable integer; numeric strings accepted. |
| `tv_archive_duration` | `TvArchiveDuration` | Yes | Normalized to text from common scalar JSON values. |
| `direct_source` | `DirectSource` | Yes | Stored as provider data; playback URL selection is handled separately. |
| `container_extension` | `ContainerExtension` | Yes | Used to form a playback URL. |

The entity also has app-managed columns such as account ID, favorite state, and last-played time. These are not fields from the Xtream response. The optional `TvgName`, `GroupTitle`, `Catchup`, `CatchupSource`, `CatchupDays`, `Timeshift`, `Radio`, `ParentCode`, `AudioTrack`, `AspectRatio`, and `RawM3uAttributes` properties are persisted when present in the entity, but are **not mapped from standard Xtream live-list JSON names** by this DTO. They are relevant to other import paths such as M3U parsing or future/custom data sources. Computed `sid`, `sname`, and `stype` properties are not database columns.

## VOD (movie) list

`get_vod_streams` returns an array:

```json
[
  {
    "stream_id": 501,
    "name": "Example Movie",
    "stream_icon": "https://provider.example/poster.jpg",
    "category_id": "20",
    "year": 2024,
    "container_extension": "mkv"
  }
]
```

| JSON field | Model property | Database use | Notes |
|---|---|---|---|
| `stream_id` | `StreamId` (`int`) | Yes | Movie identifier for the provider/account. |
| `name` | `Name` | Yes | Required. |
| `category_id` | `CategoryId` | Yes | Required string. |
| `stream_icon` | `StreamIcon` | Yes | Optional poster/image URL. |
| `year` | `ReleaseYear` | Yes | Flexible scalar normalized to string. |
| `container_extension` | `ContainerExtension` | Yes | Required; used for the playback URL. |

VOD records also have app-managed account, favorite, viewed, resume, duration, and last-watched properties. Those do not come from this list response. The `get_vod_info` response provides richer metadata separately and does not replace the persisted list record as a complete movie-details record.

## Movie details response

`get_vod_info` returns an object, commonly with `info` and `movie_data`. Providers add or omit fields:

```json
{
  "info": {
    "name": "Example Movie",
    "o_name": "Original Title",
    "movie_image": "https://provider.example/poster.jpg",
    "cover_big": "https://provider.example/large-poster.jpg",
    "plot": "Example synopsis.",
    "description": "Optional alternate synopsis.",
    "youtube_trailer": "trailer-id",
    "director": "Director Name",
    "actors": "Actor One, Actor Two",
    "cast": [{ "name": "Actor One", "character": "Lead" }],
    "crew": [],
    "genre": "Drama",
    "release_date": "2024-01-01",
    "duration": "01:42:00",
    "duration_secs": "6120",
    "rating": 7.5,
    "backdrop_path": ["https://provider.example/backdrop.jpg"],
    "subtitles": ["English"]
  },
  "movie_data": {
    "stream_id": 501,
    "name": "Example Movie",
    "category_id": "20",
    "stream_icon": "https://provider.example/poster.jpg",
    "year": "2024",
    "container_extension": "mkv"
  }
}
```

The details model tolerates additional provider-specific JSON through extension data. UI-facing derived values include title, poster, plot, backdrop, trailer, subtitles, TMDb ID, and a normalized list of cast/crew credits. `duration_secs` accepts numeric strings; selected string fields accept numeric JSON values. **Movie info is currently transient detail data, not persisted as the movie's database record.** The app uses the VOD list entity for its saved catalog and keeps image cache data separately.

## Series list and detail responses

### Series list

`get_series` returns an array. The currently mapped fields are:

```json
[
  {
    "series_id": 700,
    "category_id": "30",
    "name": "Example Series",
    "year": 2022,
    "releaseDate": "2022-01-15",
    "release_date": "2022-01-15",
    "cover": "https://provider.example/cover.jpg"
  }
]
```

| JSON field | Model property | Database use | Notes |
|---|---|---|---|
| `series_id` | `SeriesId` | Yes | Provider series identity. |
| `category_id` | `CategoryId` | Yes | Required string. |
| `name` | `Name` | Yes | Required. |
| `year` | `ReleaseYear` | Yes | Flexible scalar normalized to string. |
| `cover` | `Cover` | Yes | Optional cover image URL. |
| `releaseDate`, `release_date` | `ReleaseDate`, `ReleaseDateAlt` | No | Accepted into `[NotMapped]` compatibility properties; not saved to SQLite. |

Series records also have local account, favorite, viewed, and database ID fields. Those are managed by WinIPTV, not returned by the provider.

### Series details

`get_series_info` returns an object with `info`, `seasons`, and an `episodes` object whose property names are provider season keys (usually season numbers):

```json
{
  "info": {
    "name": "Example Series",
    "cover": "https://provider.example/cover.jpg",
    "cover_big": "https://provider.example/cover-large.jpg",
    "plot": "Series synopsis.",
    "description": "Alternate synopsis.",
    "genre": "Drama",
    "release_date": "2022-01-15",
    "rating": "8.1",
    "backdrop_path": ["https://provider.example/backdrop.jpg"],
    "cast": [{ "name": "Actor One", "character": "Lead" }],
    "crew": [],
    "director": "Director Name",
    "actors": "Actor One, Actor Two"
  },
  "seasons": [
    { "episode_count": "2", "season_number": 1 }
  ],
  "episodes": {
    "1": [
      {
        "id": "episode-9001",
        "episode_num": 1,
        "title": "Pilot",
        "container_extension": "mp4",
        "info": {
          "movie_image": "https://provider.example/episode.jpg",
          "cover": "https://provider.example/cover.jpg",
          "cover_big": "https://provider.example/cover-large.jpg",
          "plot": "Episode synopsis.",
          "description": "Alternate synopsis.",
          "duration": "00:45:00",
          "duration_secs": "2700",
          "release_date": "2022-01-15",
          "releasedate": "2022-01-15",
          "cast": [],
          "crew": [],
          "director": "Director Name",
          "actors": "Actor One"
        }
      }
    ]
  }
}
```

`seasons` entries map `episode_count` (flexible scalar string) and `season_number`. Episode arrays map the episode ID, episode number, title, extension, and `info` metadata. Provider `info` objects support extra fields, flexible cast/crew shapes, and several alternate poster/date/plot values. The UI derives normalized poster, air date, credits, and description values from these fields.

The series detail `info` and season summary are used as transient detail data. Episode records are converted into the local `SeriesEpisode` entity; persisted episode fields are series ID, season number, episode number, episode ID, title, container extension, and a derived poster URL. Account and parent-series database IDs are assigned by WinIPTV. The rest of provider episode metadata is not stored in that entity. Episode progress is stored separately by the app.

## Short and extended EPG responses

### Short EPG

The configured `get_short_epg` response is an object containing an `epg_listings` array:

```json
{
  "epg_listings": [
    {
      "id": "guide-1",
      "title": "Morning News",
      "description": "Latest headlines.",
      "start": "1790000000",
      "end": "1790003600",
      "start_timestamp": "1790000000",
      "stop_timestamp": "1790003600"
    }
  ]
}
```

| JSON field | Database use | Notes |
|---|---|---|
| `title` | Yes | Text is trimmed and opportunistically Base64-decoded; fallback is `Untitled program`. |
| `description` | Yes | Text is trimmed and opportunistically Base64-decoded; fallback is a generic description. |
| `start_timestamp`, `start` | Derived | First parseable value wins; numeric timestamps accept seconds or milliseconds, otherwise parse as a date/time. Stored as UTC. |
| `stop_timestamp`, `end` | Derived | Parsed similarly and must be later than start. |
| `id` | No | Deserialized but not used for persistence. |

The app associates imported programmes with the current service and live stream, and uses the channel ID from `epg_channel_id` when available (otherwise the stream ID). It stores import time and normalized UTC start/end in `EpgPrograms`. `EpgChannels` stores channel ID and display name. These association and import fields are app-generated rather than response properties.

### Extended EPG

The DTO for the configured full/extended EPG action represents one entry object, not a JSON array or `epg_listings` wrapper:

```json
{
  "id": "guide-1",
  "title": "Morning News",
  "description": "Latest headlines.",
  "start": "1790000000",
  "end": "1790003600",
  "now_playing": "1"
}
```

`id`, `title`, `description`, `start`, `end`, and `now_playing` are deserialized, but the current EPG cache import path persists programmes from short EPG and XMLTV. It does not currently import this extended-EPG DTO into SQLite. Providers that return an array for the configured action may not deserialize through this model without a code change.

## XMLTV (not JSON)

The application can also download XMLTV from its configured `xmltv.php` URL. It reads `<channel id="…"><display-name>…</display-name></channel>` and `<programme channel="…" start="…" stop="…"><title>…</title><desc>…</desc></programme>` elements. It persists channel ID/display name and programme channel ID, matched stream ID when possible, UTC start/end, title, description, and import time. It does not materialize the entire XMLTV document in memory.

## Fields that are often confused with stored provider data

- Favorites, viewed status, resume position, last-played/watched timestamps, account association, and local database IDs are WinIPTV state. They are not returned by the catalog endpoints.
- Movie and series descriptive details are fetched on demand; only list/catalog entities and selected episode/EPG data are persisted as described above.
- `SubscriptionExpiryDate` on the local service account is a locally maintained value; authentication returns an expiry summary, but this call does not update the account row itself.
- Image cache records are WinIPTV-managed cache metadata, not a copy of the provider's full metadata response.
- M3U playlist imports have their own text/tag mapping and are not Xtream JSON. See the [WinIPTV M3U playlist manual](m3u-playlist-manual.md) for that path.

## Provider variation and troubleshooting

- The app supports strings for selected numeric values, including category IDs, live stream IDs, category ID lists, archive flags, selected dates/ratings/durations, and timestamps. Other fields remain strongly typed and may fail to deserialize if a provider uses an unexpected type.
- Missing optional values usually deserialize to null/default. Required model members, such as category name or movie/series title fields, can make incomplete provider data unsuitable for the corresponding operation.
- Authentication failure is based on `user_info.auth != 1` or a missing `user_info` object. Do not assume `status` alone controls access.
- Provider response fields not represented in the model are generally ignored unless the corresponding details model has extension data.
- API calls use GET requests with credentials in the URL because that is how these endpoints are configured. Do not publish real request URLs, account credentials, provider responses containing personal data, or unredacted logs in bug reports.
- **The manual describes the WinIPTV implementation, not a guarantee that every Xtream-compatible provider implements these endpoints the same way**.
