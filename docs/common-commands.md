# Common Commands

Run these from the repository root.

## Restore and Build

The project targets `net10.0-windows`. This checkout has .NET SDK `10.0.404` and `11.0.101` installed. There is no repository `global.json`, so `dotnet --version` selects the newest installed SDK (currently `11.0.101` here); the .NET 10 SDK can also build this project. Check your environment with:

```powershell
dotnet --list-sdks
dotnet --version
```

Package versions are declared in `WinIPTV/WinIPTV.csproj`; see [architecture](architecture.md#runtime-and-package-versions) for the principal runtime package versions. These are the versions used by this checkout, not a claim that they are the latest upstream releases.

```powershell
dotnet restore .\WinIPTV.sln
dotnet build .\WinIPTV.sln -c Debug
```

Release build:

```powershell
dotnet build .\WinIPTV.sln -c Release
```

## Run

```powershell
dotnet run --project .\WinIPTV\WinIPTV.csproj -c Debug
```

Runtime playback still needs Windows, WebView2, LibVLC native runtime files from the app publish output, and usable IPTV credentials.

## Installer and End-User Prerequisites

The Visual Studio `FolderProfile` is configured as follows:

- Configuration: `Release | Any CPU`
- Target framework: `net10.0-windows`
- Deployment mode: self-contained
- Target runtime: `win-x64`
- Produce single file: enabled
- ReadyToRun compilation: disabled to reduce the self-contained installer size
- Target location: `WinIPTV/bin/Release/net10.0-windows/publish/win-x64`

This bundles the .NET runtime with the app; end users do not need to install the .NET runtime or SDK. The publish output contains the app's native LibVLC and SQLite files as well.

To build the installer:

1. Publish using the `FolderProfile` settings above (or use the equivalent `dotnet publish` settings).
2. Compile `InnoSetup/WinIPTVSetup.iss` with Inno Setup. The script reads the publish folder above and writes `InnoSetup/WinIPTVSetup-{version}.exe`.
3. Attach that Inno Setup `.exe` to a GitHub Release. The release installer is the user-facing download.

The installer is Windows x64 only and requires administrator privileges. It installs to `C:\Program Files\WinIPTV` without prompting for a different folder. It checks whether the Microsoft Edge WebView2 Evergreen Runtime is installed; if not, it downloads and installs the runtime silently. That installation path requires internet access.

**Users also need internet access to their authorized IPTV provider and, optionally, TMDb**.

## EF Core

The app applies migrations on startup. Use migration commands only when changing the EF model.

```powershell
dotnet ef migrations add <Name> --project .\WinIPTV\WinIPTV.csproj
dotnet ef database update --project .\WinIPTV\WinIPTV.csproj
```

Database location:

```text
%LOCALAPPDATA%\WinIPTV\WinIPTV.sqlite
```

## Logs and Runtime Output

Application logs:

```text
%LOCALAPPDATA%\WinIPTV\Logs
```

## Targeted Search

Prefer scoped searches:

```powershell
rg "NativePlayerBridge" WinIPTV\Services WinIPTV\Components\Player
rg "EntityVirtualList" WinIPTV\Components\Lists
rg "GetValueAsync|GetAsync<" WinIPTV
```

Avoid broad scans of `bin`, `obj`, `.vs`, logs, media, package caches, and raw data.
