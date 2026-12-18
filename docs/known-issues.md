# Known Issues and Gotchas

## Runtime Validation

- Full playback cannot be validated without Windows, WebView2, LibVLC native runtime files, and real IPTV provider access.
- To verify locally, run the app, authenticate an IPTV service, open Live, select a stream, and inspect `%LOCALAPPDATA%\WinIPTV\Logs`.

## SDK

- The app targets `net10.0-windows`.
- Current local SDK baseline: Microsoft .NET SDK `10.0.302` is installed.
- If `dotnet build` fails with SDK selection issues, verify `global.json` or Visual Studio/MSBuild SDK resolution before assuming the SDK is missing.

## Player

- Playback uses the native LibVLCSharp WinForms surface with a Blazor/WebView2 overlay.
- `NativePlayerBridge` is the boundary between Blazor controls and the WinForms-hosted player.
- If playback fails, check `%LOCALAPPDATA%\WinIPTV\Logs` for native player diagnostics and verify the publish/install output includes the LibVLC runtime files.
- The app no longer generates browser-playback stream files and does not require bundled FFmpeg tools for playback.

## Xtream Providers

- Provider/network failures can appear as premature HTTP response endings or forcibly closed connections.
- Treat these as remote/provider behavior unless native player diagnostics show a local playback or runtime loading fault.
- Keep the `HttpClient` path primary; PuppeteerSharp fallback should stay short-lived.

## MudBlazor 9.8.0 and Razor Notes

- The application currently references MudBlazor 9.8.0. Check the project file when diagnosing version-specific behavior.
- The component is named `MudHighlighter` (not `MudCodeHighlight`) in the current component API.
- When a `MudSelectItem` value is a string literal, use an explicit Razor expression such as `Value="@("ALL")"` to avoid Razor treating the value as markup text.
- Do not combine `@bind-Value` and `ValueChanged` on the same component. `@bind-Value` generates a `ValueChanged` handler; use `Value` and `ValueChanged` explicitly when handling changes yourself.
- `MudVirtualize.Items` expects an `ICollection<T>`. Materialize deferred LINQ queries (for example, with `ToList()`) before assigning them, or use an items provider when data should be fetched on demand.

## LocalStorageService

- Use `GetValueAsync<T>` and `SetValueAsync<T>` for structs such as `int`, `double`, and `bool`.
- Use `GetAsync<T>` and `SetAsync<T>` for reference types.
- Do not call `GetAsync<int>`.

## EntityVirtualList

- `EntityVirtualList.razor` must remain concrete and usable as `<EntityVirtualList TEntity="...">`.
- Keep shared logic in `EntityVirtualListBase<TEntity>`.
- `TEntity` is constrained to `Entity`.

## Credentials and Local Data

- Do not log IPTV credentials or full provider URLs.
- Raw API samples and credentials under `WinIPTV/data/raw` are local data and should not be scanned or committed.
