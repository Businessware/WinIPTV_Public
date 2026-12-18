# Contributing to WinIPTV

Contributions are welcome, including bug reports, provider-compatibility fixes, documentation improvements, and focused feature work. This guide describes the repository's development workflow and project-specific expectations.

## Before starting

- For a significant change, open an issue first to describe the problem or proposed approach. This helps avoid duplicated work and lets the maintainer discuss scope before a large change is made.
- For a small, self-contained correction, a pull request can be opened directly.
- Check the existing documentation and open issues before starting work.

## Development environment

WinIPTV is a Windows-only .NET 10 Windows Forms application with a BlazorWebView/WebView2 interface and a native LibVLC player. To build from source, install:

- Windows 10 or 11, 64-bit
- A .NET 10 SDK
- NuGet package restore access

WebView2, native LibVLC files, and access to a compatible IPTV provider are needed to run and validate the complete playback flow. Full playback cannot be validated on systems without those dependencies and a provider account.

From the repository root:

```powershell
dotnet restore .\WinIPTV.sln
dotnet build .\WinIPTV.sln -c Debug
dotnet run --project .\WinIPTV\WinIPTV.csproj -c Debug
```

The project targets `net10.0-windows`. There is no repository `global.json`, so the CLI uses the newest installed SDK by default. See [docs/common-commands.md](docs/common-commands.md) for SDK selection and additional commands.

Before submitting, build the solution when your environment permits. For runtime changes, describe any manual checks you performed and note provider-specific behavior that you could not verify. Do not claim playback or provider compatibility was tested unless it was.

## Project conventions

- Keep changes focused and follow the existing architecture. See [docs/architecture.md](docs/architecture.md).
- Use the current project patterns for Windows Forms, BlazorWebView, MudBlazor, EF Core, and provider integration.
- Do not introduce a Generic Host unless the change requires it.
- Keep MudBlazor components for the app UI; do not replace them with unrelated UI frameworks.
- Avoid blocking the UI thread and avoid adding `async void` methods except for UI event handlers.
- Use `HttpClient` as the primary Xtream API path; keep the PuppeteerSharp fallback short-lived.
- Do not log IPTV credentials, passwords, or full provider URLs.
- Avoid database schema and EF migration changes unless persistence requirements call for them. Include migration details when they are necessary.
- Keep generated output, local databases, logs, media files, playlists, caches, and provider samples out of commits.
- Update relevant documentation when changing behavior, configuration, supported providers, or build/release steps.

## Pull requests

Please include:

- A concise summary of what changed and why.
- The issue number, if applicable.
- Reproduction steps for bug fixes and a description of validation performed.
- Screenshots or a short recording for visible UI changes, using safe sample data.
- Notes about configuration, data migrations, or known limitations introduced by the change.

Keep pull requests focused and avoid combining unrelated cleanup with a feature or fix.

## Protect private and copyrighted data

Never include IPTV usernames or passwords, subscription URLs, private playlists, account data, provider responses with personal information, unredacted logs, paid/copyrighted media, or copyrighted artwork in issues, commits, pull requests, screenshots, or test fixtures. Use synthetic or public-domain examples. Review diffs for secrets and local paths before submitting.

## Licensing contributions

The project is licensed under [GPL-3.0-or-later](LICENSE.txt). By submitting a contribution, you agree that it may be distributed as part of this project under that license. You retain copyright in your contribution. If you are unable to contribute under these terms, contact the maintainer before submitting it.

## Security reports

Do not report exploitable vulnerabilities or expose credentials in a public issue. Use the repository's **Security** tab and choose **Report a vulnerability** to send a private report. This route must be enabled in the repository's GitHub security settings before public launch. See [SECURITY.md](SECURITY.md) for the reporting policy and fallback instructions.
