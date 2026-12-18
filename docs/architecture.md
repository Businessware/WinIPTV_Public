# WinIPTV Architecture

WinIPTV is a Windows-only `.NET 10` desktop app. The main project, `WinIPTV/WinIPTV.csproj`, uses `Microsoft.NET.Sdk.Razor`, `UseWindowsForms`, and `net10.0-windows` to host a Blazor UI inside a Windows Forms shell. No `global.json` is checked in, so the .NET CLI selects the newest installed SDK by default. The checkout environment currently has .NET SDKs 10.0.404 and 11.0.101 installed; SDK 10.0.404 is the installed .NET 10 SDK.

## Runtime and Package Versions

The package versions below are the versions declared in `WinIPTV/WinIPTV.csproj`; they are not necessarily the newest versions available upstream. Update this list when changing the project references.

| Component | Declared version |
|---|---:|
| Target framework | `net10.0-windows` |
| .NET SDK installed for .NET 10 | `10.0.404` |
| BlazorWebView for Windows Forms | `10.0.90` |
| Entity Framework Core Design and SQLite | `10.0.10` |
| Microsoft.Extensions.Validation | `10.0.16` |
| MudBlazor | `9.8.0` |
| WebView2 | `1.0.4129.50` |
| LibVLCSharp WinForms | `3.10.2` |
| VideoLAN LibVLC Windows runtime | `3.0.24` |
| PuppeteerSharp | `25.5.0` |
| Nerdbank.GitVersioning | `3.10.91` |

Other directly referenced packages and their versions are listed in the project file. The SDK selected by `dotnet --version` can differ from the .NET 10 SDK when a newer SDK is installed. Use `dotnet --list-sdks` to inspect installed SDKs.

## Projects

- `WinIPTV.sln` includes the app.
- `WinIPTV/` is the Windows Forms + BlazorWebView app.
- `WinIPTV/Observables/` contains small observable-property helpers used by app state selection models.
- `InnoSetup/` contains installer configuration.
- `assets/` contains app image/design assets.
- `docs/` contains Codex-facing and project notes.

## Startup and DI

- Entry point: `WinIPTV/Program.cs`.
- Serilog is configured in `Program.cs`, then `Application.Run(new MainForm(logfilePath))` starts the WinForms host.
- `WinIPTV/MainForm.cs` builds a `ServiceCollection` directly and assigns `BlazorWebView.Services = services.BuildServiceProvider()`.
- Do not assume a Generic Host, `appsettings.json`, ASP.NET server pipeline, or Kestrel.
- `MainForm.OnLoad` applies EF migrations with `dbContext.Database.MigrateAsync()` and initializes `AppState`.

## UI

- `WinIPTV/Routes.razor` routes to Razor pages with `MainLayout`.
- Main pages include `/`, `/live`, `/Settings`, `/application-logs`, and `/Error`.
- MudBlazor 9.8.0 is the UI component library (see the project file for the authoritative package version).
- `WinIPTV/Components/Layout/MainLayout.razor` wires the app bar, navigation, theme toggles, busy overlay, and local storage initialization.
- `WinIPTV/Components/Lists/EntityVirtualList.razor` is the concrete reusable virtual list. Its abstract code-behind base is `EntityVirtualListBase<TEntity>`.

## State and Persistence

- Shared runtime state lives in `WinIPTV/Services/AppState.cs`.
- SQLite database path is `%LOCALAPPDATA%\WinIPTV\WinIPTV.sqlite`.
- `WinIPTV/Domain/AppDbContext.cs` defines IPTV accounts, preferences, categories, streams, series, VOD, and EPG tables.
- IPTV service account passwords are converted with Windows DPAPI and stored with a `dpapi:` prefix.
- Repository services are in `WinIPTV/Services/ReplaceableRepository.cs` and `WinIPTV/Services/CrudRepository.cs`.
- `LocalStorageService` has separate struct and class APIs; use `GetValueAsync<T>` for value types and `GetAsync<T>` for reference types.

## Xtream API

- `WinIPTV/Services/XtreamService.cs` is `HttpClient` first.
- PuppeteerSharp is a short-lived fallback for provider responses that do not work through `HttpClient`.
- Provider URL templates are in `WinIPTV/WinIPTV.json`.
- Do not log provider credentials or full stream URLs.

## Player

- Playback is handled by the native LibVLCSharp WinForms player hosted by `WinIPTV/MainForm.cs`.
- Blazor components communicate with the native player through `WinIPTV/Services/NativePlayerBridge.cs`.
- `WinIPTV/Components/Player/VideoPlayer.razor` owns player slot lifecycle for Live preview and VOD views.
- `WinIPTV/Components/Player/NativePlayerOverlay.razor` renders the WebView2/Blazor control overlay.
- `WinIPTV/wwwroot/js/native-player-slot.js` reports the Blazor slot bounds to the WinForms host so the native video surface stays embedded in the correct place.
- The app no longer generates browser-playback stream files and does not bundle FFmpeg tools for playback.

## Logging

- Logs are written under `%LOCALAPPDATA%\WinIPTV\Logs`.
- Current session log path is carried by `SessionLogService`.
- Log listing, tailing, parsing, and filtering are handled by `LogFileService` and `Components/Log/LogViewer.razor`.

## To Verify

- Full runtime playback requires Windows, WebView2, LibVLC native runtime files from the app publish output, and real IPTV provider credentials.
- The project targets .NET 10; see the runtime and package version table above for the versions declared by this checkout.
