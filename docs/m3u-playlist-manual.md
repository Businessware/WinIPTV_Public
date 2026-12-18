# WinIPTV M3U Playlist Manual

This document describes how WinIPTV currently loads, parses, stores, plays, and exports M3U playlists. It documents the behavior implemented in `WinIPTV/Services/M3uPlaylistService.cs`, the shared `LiveStream`/`LiveCategory` database entities, and `WinIPTV/Services/XtreamPlaylistExportService.cs`. It is an implementation guide, not a complete specification of every M3U or IPTV playlist dialect.

M3U is a text format, not JSON. The Xtream JSON request and response shapes are described in the [WinIPTV Xtream API manual](xtream-api-manual.md).

## Supported input sources

An M3U service account can point to:

- A local playlist file path.
- A `file:` URI.
- An HTTP or HTTPS URL that returns playlist text.

WinIPTV reads the playlist during account authentication and when loading live categories/streams. The source is fetched with HTTP GET for remote playlists. Playlist and EPG references may be absolute URLs or relative paths; relative references are resolved against the remote playlist URL or local playlist directory. The current implementation does not add a separate HTTP authentication-header configuration to playlist requests. Credentials can be included by the provider in its URL if required; protect and redact such URLs.

A playlist is considered usable if parsing produces at least one playable stream entry. Lines beginning with `#` other than the supported directives are ignored. Blank lines are ignored. A media URL line is associated with the preceding `#EXTINF` entry. If no `#EXTINF` is pending, the URL line itself becomes the entry's display name.

## Playlist example

```m3u
#EXTM3U x-tvg-url="../guide/guide.xml.gz"
#EXTINF:-1 tvg-id="news.example" tvg-name="Example News" tvg-logo="https://cdn.example/news.png" group-title="News",Example News HD
../streams/news/index.m3u8
#EXTINF:-1 group-title="Sports",Example Sports
https://provider.example/live/channel/123.ts
```

WinIPTV recognizes `#EXTM3U`, `#EXTINF`, and `#EXTGRP`. Other directives, including player-specific options, are ignored. The playlist header and entries can use quoted, single-quoted, or unquoted attribute values. Attribute names are matched without regard to case. The display-name comma is recognized only when it is outside double quotes.

## Header and EPG reference

An `#EXTM3U` header may contain an EPG URL attribute. WinIPTV checks these names, in priority order:

1. `x-tvg-url`
2. `url-tvg`
3. `tvg-url`
4. `epg-url`

The first non-empty value is stored as the account's EPG source URL only if the account does not already have one configured. Relative paths are resolved relative to the playlist source. The EPG import path expects XMLTV XML; gzip-compressed XMLTV is also detected from its file bytes and decompressed. A `.gz` extension is not required for decompression detection.

Playlist EPG tags and XMLTV channel IDs are not enough to create guide data by themselves: XMLTV must contain valid `<channel>` and `<programme>` elements, and programme identifiers must match a playlist `tvg-id`/stream channel ID or a stream ID for guide-to-stream matching.

## Entry format and attribute mapping

A typical entry has an `#EXTINF` line followed by a stream URL:

```m3u
#EXTINF:-1 tvg-id="guide.id" tvg-name="Guide Name" tvg-logo="logo.png" logo="alternate.png" group-title="Category" catchup="default" catchup-source="..." catchup-days="7" timeshift="2" radio="false" parent-code="x" audio-track="en" aspect-ratio="16:9",Display Name
https://media.example/path/channel.m3u8
```

| M3U data | WinIPTV property | Database behavior |
|---|---|---|
| Display text after the `#EXTINF` attribute list | `LiveStream.Name` | Persisted. If missing, falls back to `tvg-name`, then the raw URL. |
| `tvg-id` | `EpgChannelId` | Persisted and used to associate XMLTV channel/programme data. |
| `tvg-name` | `TvgName` | Persisted. |
| `tvg-logo` then `logo` | `StreamIcon` | Persisted; `tvg-logo` takes precedence. |
| `group-title` | `GroupTitle` and generated `CategoryId` | Persisted. Missing/blank value becomes `(Uncategorized)`. |
| Entry URL line | `DirectSource` | Persisted as the resolved URL and used directly for playback. |
| URL path suffix, if present | `ContainerExtension` | Derived from the URL path and persisted in lowercase; query string is not part of the extension. |
| `catchup` | `Catchup` | Persisted. |
| `catchup-source` | `CatchupSource` | Persisted. |
| `catchup-days` | `CatchupDays` | Persisted. |
| `timeshift`, or else `tvg-shift` | `Timeshift` | Persisted; `timeshift` takes precedence. |
| `radio` | `Radio` | Persisted. |
| `parent-code` | `ParentCode` | Persisted. |
| `audio-track` | `AudioTrack` | Persisted. |
| `aspect-ratio` | `AspectRatio` | Persisted. |
| Every parsed `#EXTINF` attribute | `RawM3uAttributes` | Persisted as a JSON object string for later inspection/use. |
| `#EXTGRP:` value | Fallback group title | Used when `group-title` is absent/blank; not kept as a separate field. |
| URL line | `StreamId` | Generated deterministically from a SHA-256 hash of the resolved URL; collisions receive a deterministic alternate ID. |
| Playlist ordering | `Num` | Generated sequentially for accepted, non-duplicate entries. |
| Constant | `StreamType` | Set to `live`. |
| Constant | `CategoryIds` | Set to an empty list. |

WinIPTV also assigns the local IPTV account ID, and preserves the user's existing favorite and last-played values when refreshing stream data. A database-generated entity ID is local. Computed `sid`, `sname`, and `stype` are not stored.

### Categories and duplicate entries

Each distinct group title creates a live category. Category IDs are generated from the normalized group title using a SHA-256-derived identifier with an `m3u-` prefix. All entries without a group are assigned the fixed `(Uncategorized)` category. Category counts are calculated from the parsed streams.

The parser removes duplicate entries with the same resolved URL, generated category, display name, and `tvg-id`. Identical URLs in distinct playlist entries can still produce distinct rows where their identifying entry data differs. Stable stream IDs are based primarily on the resolved URL; duplicate-ID collisions are disambiguated by the parser.

## URL resolution and playback

- Absolute entry URLs are retained.
- Relative URLs in an HTTP(S) playlist are resolved against the playlist URL.
- Relative URLs in a local playlist are resolved against the playlist file's directory.
- An entry is playable when it has a non-empty URL. The stream is played using its `DirectSource`; WinIPTV does not construct Xtream `/live/...` URLs for M3U entries.
- The extension is inferred from the URL path only. Extensionless URLs are valid playlist entries, but the inferred extension is empty/null.

## Database refresh behavior

Live playlists use the same `LiveCategory` and `LiveStream` SQLite tables as Xtream live catalogs, associated with the selected local service account. The current live-data refresh deletes and replaces that account's live categories and streams in a database transaction. Before replacing streams, WinIPTV carries across local favorite and last-played values for matching stream IDs. Since stream IDs are derived from URLs, changing a URL can make an entry appear as a new stream and can prevent those local values from following it.

M3U accounts do not provide Xtream VOD or series JSON catalogs. Movie/series catalog refresh and Xtream playlist export features are restricted to Xtream accounts.

## XMLTV import

When an EPG URL is available in the account settings or playlist header, WinIPTV can retrieve it from a local file or HTTP(S) URL. It accepts plain or gzip-compressed XMLTV and streams the XML through the EPG importer. The importer stores channel IDs/display names and programme channel ID, matched stream ID when possible, UTC start/end, title, description, and import time. It does not store the original XML document.

The account's manually configured EPG URL takes precedence over the URL discovered in the playlist. Relative EPG paths use the same base-resolution rules as playlist stream URLs.

## Exporting M3U from Xtream catalogs

WinIPTV has a separate export feature for **Xtream** accounts. It writes `.m3u` files for live streams, movies, or series episodes using entries of the form:

```m3u
#EXTM3U
#EXTINF:-1 tvg-id="guide.id" tvg-name="Display Name" tvg-logo="https://cdn.example/logo.png" group-title="Category",Display Name
https://provider.example/live/{username}/{password}/123.ts
```

Exported URLs use credential placeholders (`{username}` and `{password}`) rather than exposing the account's credentials. The exported list is based on locally cached catalog entries and generated provider URLs; it does not include an XMLTV payload. Series episode export requires the episode catalog to have been refreshed. Export files may still reveal provider endpoint details or catalog metadata; review them before sharing.

M3U import and Xtream export are separate paths. An M3U account does not gain Xtream movie/series catalog support merely because an M3U file contains URLs that happen to point to movies or episodes.

## Current limitations and troubleshooting

- Only the implemented M3U directives and attributes described above are interpreted. Unsupported directives are ignored.
- The implementation does not currently implement HLS master-playlist parsing or parse the media manifest itself as the provider channel catalog; the input is treated as an extended M3U channel playlist.
- `#EXTINF` parsing is intentionally lightweight. Attribute values should be quoted when they contain whitespace or commas, and the display name should follow a comma outside double quotes.
- Remote playlists and EPG sources need to be reachable by HTTP(S) from the app. TLS, provider availability, expired URLs, redirects, and server-specific response behavior can affect loading.
- Playlist URLs often contain access tokens or credentials. Do not post real playlists, resolved stream URLs, account details, or unredacted logs in issues or screenshots.
- **This manual describes current WinIPTV behavior; M3U conventions vary between playlist producers and player**s.
