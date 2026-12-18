// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

namespace WinIPTV.Services;

public sealed class NativePlayerBridge
{
    public event EventHandler<PlayerSnapshot>? StateChanged;
    public event EventHandler<OpenMediaRequest>? OpenRequested;
    public event EventHandler? ClearRequested;
    public event EventHandler? PageNavigationRequested;
    public event EventHandler<PlayerBoundsRequest>? BoundsRequested;
    public event EventHandler<string>? OverlayTitleRequested;
    public event EventHandler? HideRequested;
    public event EventHandler? PlayPauseRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? ReconnectRequested;
    public event EventHandler<long>? SeekRequested;
    public event EventHandler<long>? SeekRelativeRequested;
    public event EventHandler<int>? VolumeRequested;
    public event EventHandler<int>? NetworkCachingRequested;
    public event EventHandler? MuteRequested;
    public event EventHandler? FullscreenRequested;
    public event EventHandler<int>? SubtitleTrackRequested;
    public event EventHandler<int>? AudioTrackRequested;
    public event EventHandler<bool>? DiagnosticsVisibilityRequested;
    public event EventHandler<bool>? TrackPickerVisibilityRequested;
    public event EventHandler<bool>? AppOverlayVisibilityRequested;
    public event EventHandler<bool>? PlayerOverlayExpansionRequested;

    public PlayerSnapshot Snapshot { get; private set; } = PlayerSnapshot.Empty;
    public int LiveNetworkCachingMilliseconds { get; private set; } = 1500;

    public void Publish(PlayerSnapshot snapshot)
    {
        Snapshot = snapshot;
        StateChanged?.Invoke(this, snapshot);
    }

    public Task OpenAsync(
        string source,
        PlaybackMode playbackMode,
        PlaybackStreamContext? streamContext,
        string? overlayTitle,
        int networkCachingMilliseconds)
    {
        OpenRequested?.Invoke(
            this,
            new OpenMediaRequest(source, playbackMode, streamContext, overlayTitle, networkCachingMilliseconds));
        return Task.CompletedTask;
    }

    public Task ClearAsync()
    {
        ClearRequested?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task PrepareForPageNavigationAsync()
    {
        PageNavigationRequested?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task SetBoundsAsync(PlayerBoundsRequest request)
    {
        BoundsRequested?.Invoke(this, request);
        return Task.CompletedTask;
    }

    public Task SetOverlayTitleAsync(string? overlayTitle)
    {
        OverlayTitleRequested?.Invoke(this, overlayTitle ?? string.Empty);
        return Task.CompletedTask;
    }

    public Task HideAsync()
    {
        HideRequested?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task TogglePlayPauseAsync()
    {
        PlayPauseRequested?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        StopRequested?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task ReconnectAsync()
    {
        ReconnectRequested?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task SeekAsync(long milliseconds)
    {
        SeekRequested?.Invoke(this, milliseconds);
        return Task.CompletedTask;
    }

    public Task SeekRelativeAsync(long milliseconds)
    {
        SeekRelativeRequested?.Invoke(this, milliseconds);
        return Task.CompletedTask;
    }

    public Task SetVolumeAsync(int volume)
    {
        VolumeRequested?.Invoke(this, volume);
        return Task.CompletedTask;
    }

    public Task SetNetworkCachingAsync(int milliseconds)
    {
        LiveNetworkCachingMilliseconds = Math.Clamp(milliseconds, 300, 5000);
        NetworkCachingRequested?.Invoke(this, LiveNetworkCachingMilliseconds);
        return Task.CompletedTask;
    }

    public Task ToggleMuteAsync()
    {
        MuteRequested?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task ToggleFullscreenAsync()
    {
        FullscreenRequested?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task SelectSubtitleTrackAsync(int trackId)
    {
        SubtitleTrackRequested?.Invoke(this, trackId);
        return Task.CompletedTask;
    }

    public Task SelectAudioTrackAsync(int trackId)
    {
        AudioTrackRequested?.Invoke(this, trackId);
        return Task.CompletedTask;
    }

    public Task SetDiagnosticsVisibleAsync(bool isVisible)
    {
        DiagnosticsVisibilityRequested?.Invoke(this, isVisible);
        return Task.CompletedTask;
    }

    public Task SetTrackPickerVisibleAsync(bool isVisible)
    {
        TrackPickerVisibilityRequested?.Invoke(this, isVisible);
        return Task.CompletedTask;
    }

    public Task SetAppOverlayVisibleAsync(bool isVisible)
    {
        AppOverlayVisibilityRequested?.Invoke(this, isVisible);
        return Task.CompletedTask;
    }

    public Task SetPlayerOverlayExpandedAsync(bool isExpanded)
    {
        PlayerOverlayExpansionRequested?.Invoke(this, isExpanded);
        return Task.CompletedTask;
    }
}

public enum PlaybackMode
{
    Vod,
    Live
}

public enum PlayerChromeLayout
{
    MiniLive,
    FullLive,
    Vod
}

public sealed record OpenMediaRequest(
    string Source,
    PlaybackMode PlaybackMode,
    PlaybackStreamContext? StreamContext,
    string? OverlayTitle,
    int NetworkCachingMilliseconds);

public sealed record PlayerBoundsRequest(
    double Left,
    double Top,
    double Width,
    double Height,
    double ViewportWidth,
    double ViewportHeight,
    bool IsVisible);

public sealed record TrackSnapshot(int Id, string Name);

public sealed record PlayerSnapshot(
    PlaybackMode PlaybackMode,
    PlayerChromeLayout ChromeLayout,
    bool HasMedia,
    bool IsLive,
    bool CanSeek,
    bool IsPlaying,
    bool IsBuffering,
    bool HasError,
    bool IsFinished,
    bool IsFullscreen,
    bool IsMuted,
    bool ControlsVisible,
    string Source,
    string OverlayTitle,
    string ReturnUrl,
    string BackButtonLabel,
    string NextItemUrl,
    string NextItemTitle,
    string StreamTypeLabel,
    string StatusText,
    long TimeMilliseconds,
    long LengthMilliseconds,
    int Volume,
    int NetworkCachingMilliseconds,
    int ReconnectCount,
    int SelectedSubtitleTrackId,
    IReadOnlyList<TrackSnapshot> SubtitleTracks,
    int SelectedAudioTrackId,
    IReadOnlyList<TrackSnapshot> AudioTracks,
    bool DiagnosticsVisible,
    IReadOnlyList<string> DiagnosticLines)
{
    public bool HasSubtitleTracks => SubtitleTracks.Count > 0;
    public bool HasAudioTracks => AudioTracks.Count > 0;
    public string LastDiagnostic => DiagnosticLines.Count == 0 ? string.Empty : DiagnosticLines[^1];

    public static PlayerSnapshot Empty { get; } = new(
        PlaybackMode: PlaybackMode.Vod,
        ChromeLayout: PlayerChromeLayout.Vod,
        HasMedia: false,
        IsLive: false,
        CanSeek: false,
        IsPlaying: false,
        IsBuffering: false,
        HasError: false,
        IsFinished: false,
        IsFullscreen: false,
        IsMuted: false,
        ControlsVisible: true,
        Source: string.Empty,
        OverlayTitle: string.Empty,
        ReturnUrl: string.Empty,
        BackButtonLabel: string.Empty,
        NextItemUrl: string.Empty,
        NextItemTitle: string.Empty,
        StreamTypeLabel: "None",
        StatusText: "Ready",
        TimeMilliseconds: 0,
        LengthMilliseconds: 0,
        Volume: 80,
        NetworkCachingMilliseconds: 1500,
        ReconnectCount: 0,
        SelectedSubtitleTrackId: -1,
        SubtitleTracks: Array.Empty<TrackSnapshot>(),
        SelectedAudioTrackId: -1,
        AudioTracks: Array.Empty<TrackSnapshot>(),
        DiagnosticsVisible: false,
        DiagnosticLines: Array.Empty<string>());
}
