# WinIPTV

WinIPTV is a Windows desktop IPTV application built with .NET 10. It combines a Windows Forms host, a Blazor interface, and a native LibVLC player.

**It is intended for users who already have lawful access to an IPTV service compatible with the provider APIs configured by the application**.

> **Status:** actively developed. Playback and provider compatibility depend on the service, stream format, network, and local runtime. This project does not provide IPTV subscriptions or content.

## Features

- Live TV, video on demand, series, categories, and electronic program guide views
- Provider account profiles using Xtream Codes-compatible endpoints and M3U playlist support
- Native LibVLC playback with an in-app Blazor overlay
- Local preferences and catalog data stored in SQLite
- Dark/light appearance options, search, and application log viewer
- Optional TMDb metadata integration

## Screenshots

### Service provide master/detail view
Service **iptv-org.github.io** courtesy of: https://github.com/iptv-org/iptv.
Service **Free-TV** courtesy of: https://github.com/Free-TV/IPTV.

![WinIPTV](docs/screens/services.jpg)

### Live view with category/stream selectors and live player
Displayed M3U list courtesy of: https://github.com/iptv-org/iptv.

![WinIPTV](docs/screens/live_view.jpg)

### View with player full-size in scaleable window
Can also display full-screen for normal viewing.

![WinIPTV](docs/screens/play.jpg)

### Movie poster view
Logos, backdrop, headshots and other metadata provided by (optional) TMDB API interface supported by WinIPTV.

![WinIPTV](docs/screens/movie_poster.jpg)

### Series poster view
Logos, backdrop, headshots and other metadata provided by (optional) TMDB API interface supported by WinIPTV.

![WinIPTV](docs/screens/series_poster.jpg)

### Preferences view

![WinIPTV](docs/screens/preferences.jpg)

### Theme dark/light mode
Displayed M3U list courtesy of: https://github.com/iptv-org/iptv.

![WinIPTV](docs/screens/light_mode.jpg)

## Installation

Download the latest **WinIPTVSetup** `.exe` from the repository's GitHub **Releases** page. The installer is for **Windows x64 only**. It installs the self-contained .NET 10 app and its native LibVLC and SQLite files; users do not need to install the .NET runtime or SDK.

Some standard LibVLC plugins that WinIPTV does not need have been omitted to reduce the installation footprint. The trimmed set includes stream-output and scripting features, plus selected specialist protocols and media formats; common IPTV playback support remains included.

Setup installs the app to `%ProgramFiles%\WinIPTV` and does not show an installation-folder selection page.

The installer checks for the Microsoft Edge WebView2 Runtime. If it is missing, setup downloads and silently installs the Evergreen Runtime. This requires an internet connection during installation. Setup installs for all users and requires administrator privileges.

To use the application, you also need:

- Windows 10 or 11, 64-bit
- An internet connection to your IPTV provider
- A valid account and authorization from a compatible IPTV provider to access content
- Internet access for optional TMDb metadata lookups

**No IPTV subscription or media content is included with WinIPTV**.

The app stores its SQLite database and logs under `%LOCALAPPDATA%\WinIPTV`. Provider passwords are protected with Windows DPAPI for the current Windows user/device; this is not a portable credential vault. Treat application logs and database backups as potentially sensitive.

## Build from source

Building requires the .NET 10 SDK. The project targets `net10.0-windows`; see [common commands](docs/common-commands.md) for SDK selection, build, and packaging details.

## Build and run

```powershell
dotnet restore .\WinIPTV.sln
dotnet build .\WinIPTV.sln -c Debug
dotnet run --project .\WinIPTV\WinIPTV.csproj -c Debug
```

For release packaging settings and steps, see [common commands](docs/common-commands.md). At first start, the app creates or updates its local database using EF Core migrations. Configure a provider in the app before testing playback.

## Architecture

- `WinIPTV/Program.cs` configures logging and starts the single-instance WinForms application.
- `WinIPTV/MainForm.cs` registers services directly and hosts the Blazor UI through `BlazorWebView`/WebView2.
- Razor pages and MudBlazor components implement the UI.
- `XtreamService` and provider services communicate with compatible IPTV endpoints; PuppeteerSharp is a limited fallback for selected provider responses.
- `NativePlayerBridge` connects Blazor controls to the LibVLC player hosted by WinForms.
- EF Core with SQLite stores account metadata, catalogs, and preferences locally.

See [architecture](docs/architecture.md) for more detail.

## Known limitations

- Windows-only; there is no supported Linux, macOS, or mobile build.
- IPTV provider APIs are inconsistent and may change without notice; some services may not work.
- Playback depends on provider availability, supported codecs/formats, network conditions, and LibVLC runtime packaging.
- Full end-to-end verification requires Windows, WebView2, native LibVLC files, and a real provider account.
- The Xtream API documentation in `docs/` is community-derived, not an official specification; verify endpoint behavior with your provider.
- See [known issues](docs/known-issues.md) for current development caveats.

## Contributing

Contributions are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) for development setup, project conventions, pull-request guidance, and licensing terms. Do not post credentials, private playlists, copyrighted media, or sensitive logs in public issues. See [SECURITY.md](SECURITY.md) for private vulnerability reporting.

## Privacy and lawful use

**You are responsible for using the application with services and content you are authorized to access. The project does not provide, host, or endorse any commercial stream source. Do not use it to circumvent access controls or applicable law. Review provider terms and local law before use.**

## Disclaimer

WinIPTV is provided under the terms of its [GPL-3.0-or-later license](LICENSE.txt), including that license's warranty disclaimer. To the extent permitted by applicable law, the authors and contributors provide no additional warranties and make no guarantee that the application will be uninterrupted, error-free, secure, compatible with a particular provider, or continue to work with third-party services. Third-party playlists, providers, websites, streams, and metadata are outside the project's control; references to them do not constitute endorsement or a guarantee of availability, accuracy, legality, or safety. You are responsible for how you use the application and for ensuring that you have the necessary rights and permissions. Nothing in this notice excludes or limits a right or liability that applicable law does not allow to be excluded or limited.

## License

WinIPTV is licensed under the GNU General Public License v3.0 or (at your option) any later version. See [LICENSE.txt](LICENSE.txt). Third-party packages and native components have their own licenses; the application includes an in-app third-party license page. The GPL license does not grant rights to the WinIPTV name, logo, or third-party content.

## References

### WinIPTV documentation

- [Architecture](docs/architecture.md) - application structure and runtime flow.
- [Xtream API manual](docs/xtream-api-manual.md) - JSON structures and fields consumed by this WinIPTV implementation.
- [M3U playlist manual](docs/m3u-playlist-manual.md) - playlist parsing, supported attributes, persistence, playback, and XMLTV handling.
- [Common commands](docs/common-commands.md) - build, publish, and installer instructions.

### M3U playlist projects

These third-party repositories provide playlist examples or collections. WinIPTV does not host, verify, or endorse the availability, legality, or licensing of their channel streams. Review each project's terms and the rights applicable to any content before use.

- [iptv-org/iptv](https://github.com/iptv-org/iptv) - community-maintained IPTV channel collection.
- [Free-TV/IPTV](https://github.com/Free-TV/IPTV) - community-maintained free IPTV playlist collection.

### Frameworks and libraries

- [Windows Forms for .NET](https://learn.microsoft.com/dotnet/desktop/winforms/) - Microsoft documentation for the desktop UI framework.
- [Build a Windows Forms Blazor app](https://learn.microsoft.com/aspnet/core/blazor/hybrid/tutorials/windows-forms?view=aspnetcore-10.0) - Microsoft tutorial for hosting Blazor components in Windows Forms.
- [WebView2 distribution](https://learn.microsoft.com/microsoft-edge/webview2/concepts/distribution) - Microsoft guidance for the Evergreen WebView2 Runtime used by the installer.
- [LibVLCSharp documentation](https://github.com/videolan/libvlcsharp/tree/3.x/docs) - VideoLAN bindings and usage guidance for LibVLC.
- [VideoLAN.LibVLC.Windows](https://www.nuget.org/packages/VideoLAN.LibVLC.Windows/) - native Windows LibVLC package used by the app.
- [MudBlazor documentation](https://www.mudblazor.com/docs/) - component reference for the UI library.
- [EF Core SQLite provider](https://learn.microsoft.com/ef/core/providers/sqlite) - Microsoft documentation for the local SQLite persistence provider.
- [TMDb API documentation](https://developer.themoviedb.org/docs) - documentation for the optional movie and series metadata integration.
- [XMLTV format](https://wiki.xmltv.org/index.php/XMLTVFormat) - reference for the XMLTV programme-guide format accepted by the app.
