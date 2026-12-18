// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Web.WebView2.WinForms;
using MudBlazor;
using MudBlazor.Utilities;
using MudBlazor.Services;
using Serilog;
using Serilog.Extensions.Logging;
using WinIPTV.Controls;
using WinIPTV.Domain;
using WinIPTV.Properties;
using WinIPTV.Services;
using AppResources = WinIPTV.Properties.Resources;

namespace WinIPTV
{
    public enum SizingBorder
    {
        Left = 1,
        Right = 2,
        Top = 3,
        Bottom = 6,
        TopLeft = 4,
        TopRight = 5,
        BottomLeft = 7,
        BottomRight = 8
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public partial class MainForm : Form
    {
        private FormWindowState _currentWindowState;
        private FormWindowState _lastNonMinimizedWindowState;
        private FormBorderStyle _previousBorderStyle;
        private Rectangle _previousBounds;
        private bool _wasMaximized;
        private const int MinimumSplashVisibleMilliseconds = 3600;
        private const double LockedWebViewZoomFactor = 1d;
        private const double WebViewZoomTolerance = 0.001d;
        private static readonly System.Drawing.Color StartupBackgroundColor =
            System.Drawing.Color.FromArgb(50, 51, 61);
        private AppState? _appState;
        private ThemeService? _themeService;
        private StartupSplashForm? _startupSplash;
        private readonly string? _sessionLogFilePath;
        private readonly NativePlayerBridge _nativePlayerBridge = new();
        private readonly System.Windows.Forms.Timer _nativePlayerStateTimer = new() { Interval = 250 };
        private readonly System.Windows.Forms.Timer _nativePlayerOverlayHideTimer = new() { Interval = 3000 };
        private readonly System.Windows.Forms.Timer _nativePlayerOverlayAnimationTimer = new() { Interval = 15 };
        private readonly Queue<string> _nativePlayerDiagnostics = new();
        private readonly object _nativePlayerDiagnosticLock = new();
        private ServiceProvider? _nativeOverlayServices;
        private Panel? _nativePlayerPanel;
        private VideoView? _nativeVideoView;
        private BlazorWebView? _nativePlayerOverlay;
        private LibVLC? _libVlc;
        private MediaPlayer? _mediaPlayer;
        private Media? _currentNativeMedia;
        private PlaybackStreamContext? _nativeStreamContext;
        private string _nativePlayerSource = string.Empty;
        private string _nativePlayerOverlayTitle = string.Empty;
        private PlaybackMode _nativePlaybackMode = PlaybackMode.Live;
        private int _nativeNetworkCachingMilliseconds = 1000;
        private int _nativeReconnectCount;
        private long _nativeLastKnownVodLengthMilliseconds;
        private long? _nativePendingStartSeekMilliseconds;
        private DateTimeOffset _nativeLastStatePublishedAt = DateTimeOffset.MinValue;
        private int _nativeLastBufferingPercent = -1;
        private Point _nativeLastCursorPosition;
        private int _nativeOverlayTargetHeight = StandardNativeOverlayHeight;
        private Rectangle? _nativePlayerWindowedBounds;
        private bool _nativePlayerIsFullscreen;
        private bool _nativeControlsVisible = true;
        private bool _nativeIsPlaying;
        private bool _nativeIsBuffering;
        private bool _nativeHasError;
        private bool _nativeIsFinished;
        private bool _nativeDiagnosticsVisible;
        private bool _nativeTrackPickerVisible;
        private bool _nativeAppOverlayVisible;
        private bool _nativePlayerOverlayExpanded;
        private bool _nativePlayerDisposing;
        private double _nativePlayerSlotCssWidth;
        private double _nativeOverlayScaleY = 1d;
        private string _nativeLastPlaybackError = string.Empty;
        private bool _isShuttingDown;
        private bool _startupInitializationComplete;
        private bool _blazorFirstRenderComplete;
        private bool _startupSplashDismissalStarted;
        private DateTimeOffset _startupSplashShownAt;

        public Action? HasResized;

        public bool IsFullScreen => FormBorderStyle == FormBorderStyle.None;

        private const int MiniLiveLayoutWidth = 900;
        private const int MiniLiveOverlayHeight = 36;
        private const int StandardNativeOverlayHeight = 96;
        private const int NextPromptNativeOverlayHeight = 158;
        private const int TrackPickerNativeOverlayHeight = 148;
        private const int ExpandedNativeOverlayHeight = 284;

        public MainForm(string? sessionLogFilePath = null)
        {
            _sessionLogFilePath = sessionLogFilePath;
            InitializeComponent();
            ApplyStartupBackground();
            ShowStartupSplash();
            SetStartupStatus("Preparing WinIPTV...");

            _currentWindowState = WindowState;
            _lastNonMinimizedWindowState = WindowState;

            IConfigurationRoot config = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("WinIPTV.json", optional: false, reloadOnChange: true)
                .Build();

            AppSettings appSettings = config.GetSection("AppSettings").Get<AppSettings>()!;

            var services = new ServiceCollection();

            // Wire up Serilog for DI into services
            services.AddSingleton<ILoggerFactory>(sp =>
                new SerilogLoggerFactory(Log.Logger, dispose: false));
            services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
            _ = services.AddLocalization();

            services.AddSingleton(sp =>
            {
                var svc = new SessionLogService();
                svc.SetSessionLogFilePath(_sessionLogFilePath);
                return svc;
            });
            services.AddSingleton<LogFileService>();
            services.AddSingleton<LogViewerState>();
            _ = services.AddSingleton(appSettings);
            _ = services.AddWindowsFormsBlazorWebView();
            _ = services.AddMudServices(config =>
            {
                config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter;
                config.SnackbarConfiguration.PreventDuplicates = true;
                config.SnackbarConfiguration.NewestOnTop = false;
                config.SnackbarConfiguration.ShowCloseIcon = false;
                config.SnackbarConfiguration.VisibleStateDuration = 3000;
                config.SnackbarConfiguration.HideTransitionDuration = 400;
                config.SnackbarConfiguration.ShowTransitionDuration = 400;
                config.SnackbarConfiguration.SnackbarVariant = Variant.Filled;
            });
            _ = services.AddSingleton(this);
            _ = services.AddSingleton<ThemeService>();
            _ = services.AddSingleton<IXtreamService, XtreamService>();
            _ = services.AddSingleton<ILiveProviderService, XtreamLiveProviderService>();
            _ = services.AddSingleton<ILiveProviderService, M3uPlaylistService>();
            _ = services.AddSingleton<LiveProviderServiceFactory>();
            _ = services.AddSingleton<IEpgCacheService, EpgCacheService>();
            _ = services.AddSingleton<IPlayerService, PlayerService>();
            _ = services.AddSingleton<AppState>();
            _ = services.AddSingleton<AppIcons>();
            _ = services.AddSingleton<AppDataManager>();
            _ = services.AddSingleton<LocalStorageService>();
            _ = services.AddSingleton(_nativePlayerBridge);
            _ = services.AddScoped<IImageCacheService, ImageCacheService>();
            _ = services.AddScoped<ITmdbMetadataService, TmdbMetadataService>();
            _ = services.AddScoped<VodMovieProgressService>();
            _ = services.AddScoped<SeriesEpisodeProgressService>();
            _ = services.AddScoped<IXtreamPlaylistExportService, XtreamPlaylistExportService>();
            _ = services.AddScoped<IptvServiceAccountManager>();

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dbDirectory = Path.Combine(localAppData, AssemblyInfo.Product!);
            _ = Directory.CreateDirectory(dbDirectory);
            string dbPath = Path.Combine(dbDirectory, $"{AssemblyInfo.Product!}.sqlite");
            _ = services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite($"Data Source={dbPath}"));

            _ = services.AddScoped(typeof(IRepository<>), typeof(ReplaceableRepository<>));
            _ = services.AddScoped(typeof(ICrudRepository<>), typeof(CrudRepository<>));

            BlazorWebView.Services = services.BuildServiceProvider();

            SetStartupStatus("Initializing player...");
            InitializeNativePlayerSurface(BlazorWebView.Services);
            SetStartupStatus("Initializing interface...");
            InitializeBlazorWebView();
            WireNativePlayerBridge();
            RegisterHotKey();
            SetupWebViewEventBridge();
        }

        private const int WM_SIZING = 0x0214;
        private const double AspectRatio = 16d / 9d;

        private const int WM_SIZE = 0x0005;
        private const int WM_SETTINGCHANGE = 0x001A;
        private const int SIZE_RESTORED = 0;
        private const int SIZE_MINIMIZED = 1;
        private const int SIZE_MAXIMIZED = 2;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int dwAttribute,
            ref int pvAttribute,
            int cbAttribute);

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_SETTINGCHANGE)
            {
                _themeService?.RefreshWindowsTheme();
            }

            if (m.Msg == WM_SIZING)
            {
                RECT rect = Marshal.PtrToStructure<RECT>(m.LParam);

                int windowWidth = rect.Right - rect.Left;
                int windowHeight = rect.Bottom - rect.Top;

                int ncWidth = Width - ClientSize.Width;
                int ncHeight = Height - ClientSize.Height;

                int clientWidth = windowWidth - ncWidth;
                int clientHeight = windowHeight - ncHeight;

                switch ((SizingBorder)m.WParam.ToInt32())
                {
                    case SizingBorder.Left:
                    case SizingBorder.Right:
                        clientHeight = (int)(clientWidth / AspectRatio);
                        break;
                    case SizingBorder.Top:
                    case SizingBorder.Bottom:
                        clientWidth = (int)(clientHeight * AspectRatio);
                        break;
                    case SizingBorder.TopLeft:
                        break;
                    case SizingBorder.TopRight:
                        break;
                    case SizingBorder.BottomLeft:
                        break;
                    case SizingBorder.BottomRight:
                        break;
                    default:
                        clientHeight = (int)(clientWidth / AspectRatio);
                        break;
                }

                windowWidth = clientWidth + ncWidth;
                windowHeight = clientHeight + ncHeight;

                rect.Right = rect.Left + windowWidth;
                rect.Bottom = rect.Top + windowHeight;

                Marshal.StructureToPtr(rect, m.LParam, true);
            }

            if (m.Msg == WM_SIZE)
            {
                if (_nativePlayerIsFullscreen && _nativePlayerPanel is not null)
                {
                    _nativePlayerPanel.Bounds = GetNativePlayerFullscreenBounds();
                    PositionNativePlayerOverlay();
                    EnsureNativePlayerOverlayFront();
                }

                int wParam = m.WParam.ToInt32();
                switch (wParam)
                {
                    case SIZE_RESTORED:
                        if (_currentWindowState != FormWindowState.Normal)
                        {
                            _currentWindowState = WindowState;
                            _lastNonMinimizedWindowState = FormWindowState.Normal;
                            HideContent();
                            HasResized?.Invoke();
                        }
                        break;
                    case SIZE_MAXIMIZED:
                        if (_currentWindowState != FormWindowState.Maximized)
                        {
                            _currentWindowState = WindowState;
                            _lastNonMinimizedWindowState = FormWindowState.Maximized;
                            HideContent();
                            HasResized?.Invoke();
                        }
                        break;
                    case SIZE_MINIMIZED:
                        if (_currentWindowState != FormWindowState.Minimized)
                        {
                            _currentWindowState = WindowState;
                            ShowContent();
                            HasResized?.Invoke();
                        }
                        break;
                    default:
                        break;
                }
            }

            base.WndProc(ref m);
        }

        private void RegisterHotKey()
        {
            KeyPreview = true;
            KeyDown += (sender, e) =>
            {
                if (e.KeyCode == Keys.F11)
                {
                    ToggleFullScreen();
                    e.Handled = true;
                }
            };
        }

        public bool ContentShown => !OverlayPanel.Visible;

        private void ApplyStartupBackground()
        {
            BackColor = StartupBackgroundColor;
            BlazorWebView.BackColor = StartupBackgroundColor;
            OverlayPanel.BackColor = StartupBackgroundColor;
            TrySetWebViewBackground(BlazorWebView, StartupBackgroundColor);
        }

        private void HideContent()
        {
            if (!OverlayPanel.Visible)
            {
                OverlayPanel.Visible = true;
            }
        }

        private void ShowContent()
        {
            _blazorFirstRenderComplete = true;
            TryDismissStartupSplash();

            if (OverlayPanel.Visible)
            {
                OverlayPanel.Visible = false;
            }
        }

        private void ShowStartupSplash()
        {
            if (_startupSplash is null || _startupSplash.IsDisposed)
            {
                _startupSplash = new StartupSplashForm(this, CreateStartupSplashPalette());
            }

            _startupSplashShownAt = DateTimeOffset.UtcNow;
            _startupSplash.ShowSplash();
            _startupSplash.Update();
        }

        private StartupSplashPalette CreateStartupSplashPalette()
        {
            if (_themeService is null)
            {
                return new StartupSplashPalette(
                    StartupBackgroundColor,
                    System.Drawing.Color.FromArgb(245, 247, 250, 252),
                    System.Drawing.Color.FromArgb(172, 185, 198),
                    System.Drawing.Color.FromArgb(236, 129, 42),
                    System.Drawing.Color.FromArgb(80, 92, 97, 110),
                    System.Drawing.Color.FromArgb(236, 129, 42),
                    System.Drawing.Color.FromArgb(125, 226, 232, 238),
                    LoadStartupLogoSvg(isDarkMode: true));
            }

            var theme = _themeService.CurrentTheme;
            Palette palette = _themeService.IsDarkMode ? theme.PaletteDark : theme.PaletteLight;
            var background = ToDrawingColor(palette.Background);
            var primaryText = ToDrawingColor(palette.TextPrimary);
            var secondaryText = ToDrawingColor(palette.TextSecondary);
            var accent = ToDrawingColor(palette.Primary);
            var progressTrack = BlendColors(background, primaryText, _themeService.IsDarkMode ? 0.14f : 0.10f);
            var progressFill = BlendColors(background, accent, _themeService.IsDarkMode ? 0.82f : 0.68f);
            var versionText = BlendColors(background, secondaryText, 0.72f);

            return new StartupSplashPalette(
                background,
                primaryText,
                secondaryText,
                accent,
                progressTrack,
                progressFill,
                versionText,
                LoadStartupLogoSvg(_themeService.IsDarkMode));
        }

        private static string LoadStartupLogoSvg(bool isDarkMode)
        {
            var logoBytes = isDarkMode
                ? AppResources.WinIPTV_Text_Light
                : AppResources.WinIPTV_Text_Dark;
            return Encoding.UTF8.GetString(logoBytes);
        }

        private static System.Drawing.Color ToDrawingColor(MudColor color) =>
            System.Drawing.Color.FromArgb(color.A, color.R, color.G, color.B);

        private static System.Drawing.Color BlendColors(
            System.Drawing.Color source,
            System.Drawing.Color target,
            float amount)
        {
            amount = Math.Clamp(amount, 0, 1);
            return System.Drawing.Color.FromArgb(
                255,
                (int)(source.R + (target.R - source.R) * amount),
                (int)(source.G + (target.G - source.G) * amount),
                (int)(source.B + (target.B - source.B) * amount));
        }

        private void SetStartupStatus(string status)
        {
            _startupSplash?.SetStatus(status);
            _startupSplash?.Update();
        }

        private void TryDismissStartupSplash()
        {
            if (!_startupInitializationComplete
                || !_blazorFirstRenderComplete
                || _startupSplashDismissalStarted)
            {
                return;
            }

            _startupSplashDismissalStarted = true;
            _ = DismissStartupSplashAsync();
        }

        private async Task DismissStartupSplashAsync()
        {
            var visibleFor = DateTimeOffset.UtcNow - _startupSplashShownAt;
            var remainingDelay = TimeSpan.FromMilliseconds(MinimumSplashVisibleMilliseconds) - visibleFor;
            if (remainingDelay > TimeSpan.Zero)
            {
                await Task.Delay(remainingDelay);
            }

            if (IsDisposed)
            {
                return;
            }

            SetStartupStatus("Opening WinIPTV...");
            var splash = _startupSplash;
            _startupSplash = null;
            splash?.BeginClose();
        }

        public Rectangle GetViewRectangle()
        {
            return BlazorWebView.Bounds;
        }

        public async Task<bool> StopPlayerAsync()
        {
            try
            {
                _ = _nativePlayerBridge.StopAsync();
                await BlazorWebView.WebView.CoreWebView2.ExecuteScriptAsync("window.stopPlayer()");
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void InitializeNativePlayerSurface(IServiceProvider services)
        {
            _nativePlayerPanel = new Panel
            {
                BackColor = System.Drawing.Color.Black,
                BorderStyle = BorderStyle.None,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                Visible = false
            };
            _nativePlayerPanel.Resize += (_, _) => PositionNativePlayerOverlay();
            _nativePlayerPanel.MouseMove += (_, _) => ShowNativeControlsTemporarily();
            _nativePlayerPanel.MouseClick += (_, _) => ShowNativeControlsTemporarily();
            Controls.Add(_nativePlayerPanel);

            try
            {
                Core.Initialize();

                _libVlc = new LibVLC(
                    "--no-video-title-show",
                    "--avcodec-hw=any",
                    "--verbose=2",
                    "--network-caching=1000",
                    "--file-caching=300");
                _libVlc.Log += (_, args) =>
                    AddNativeDiagnostic(args.Level.ToString(), args.Module ?? "libvlc", args.Message);

                _mediaPlayer = new MediaPlayer(_libVlc)
                {
                    EnableHardwareDecoding = true,
                    Volume = 80
                };

                _mediaPlayer.Playing += (_, _) => RunOnUiThread(() =>
                {
                    if (!CanUseNativePlayer())
                    {
                        return;
                    }

                    _nativeIsPlaying = true;
                    _nativeIsBuffering = false;
                    _nativeIsFinished = false;
                    ApplyPendingNativeStartSeek();
                    PublishNativePlayerState(_nativePlaybackMode == PlaybackMode.Live ? "Live" : "Playing");
                    ScheduleNativeControlsHide();
                });
                _mediaPlayer.Paused += (_, _) => RunOnUiThread(() =>
                {
                    if (!CanUseNativePlayer())
                    {
                        return;
                    }

                    _nativeIsPlaying = false;
                    _nativeIsBuffering = false;
                    _nativeIsFinished = false;
                    ShowNativeControls();
                    PublishNativePlayerState("Paused");
                });
                _mediaPlayer.Stopped += (_, _) => RunOnUiThread(() =>
                {
                    if (!CanUseNativePlayer())
                    {
                        return;
                    }

                    _nativeIsPlaying = false;
                    _nativeIsBuffering = false;
                    _nativeIsFinished = false;
                    ShowNativeControls();
                    PublishNativePlayerState("Stopped");
                });
                _mediaPlayer.EndReached += (_, _) => RunOnUiThread(() =>
                {
                    if (!CanUseNativePlayer())
                    {
                        return;
                    }

                    _nativeIsPlaying = false;
                    _nativeIsBuffering = false;
                    _nativeIsFinished = true;
                    ShowNativeControls();
                    PublishNativePlayerState("Finished");
                });
                _mediaPlayer.EncounteredError += (_, _) => RunOnUiThread(() =>
                {
                    if (!CanUseNativePlayer())
                    {
                        return;
                    }

                    _nativeIsPlaying = false;
                    _nativeIsFinished = false;
                    _nativeHasError = true;
                    _nativeDiagnosticsVisible = true;
                    _nativeLastPlaybackError = GetLastNativeDiagnostic() ?? "LibVLC reported a playback error.";
                    AddNativeDiagnostic("Error", "player", "MediaPlayer.EncounteredError fired.");
                    ShowNativeControls();
                    PublishNativePlayerState($"Playback error: {_nativeLastPlaybackError}");
                });
                _mediaPlayer.Buffering += (_, args) => RunOnUiThread(() =>
                {
                    if (!CanUseNativePlayer())
                    {
                        return;
                    }

                    _nativeIsBuffering = args.Cache < 100;
                    if (_nativeIsBuffering)
                    {
                        ShowNativeControls();
                    }

                    var bufferingPercent = (int)Math.Clamp(Math.Round(args.Cache), 0, 100);
                    if (!_nativeIsBuffering
                        || _nativeLastBufferingPercent < 0
                        || Math.Abs(bufferingPercent - _nativeLastBufferingPercent) >= 10)
                    {
                        _nativeLastBufferingPercent = _nativeIsBuffering ? bufferingPercent : -1;
                        PublishNativePlayerState(_nativeIsBuffering ? $"Buffering {bufferingPercent}%" : GetNativeStatusText());
                    }
                });
                _mediaPlayer.LengthChanged += (_, _) => RunOnUiThread(() =>
                {
                    ApplyPendingNativeStartSeek();
                    if (CanUseNativePlayer()) { PublishNativePlayerState(); }
                });
                _mediaPlayer.TimeChanged += (_, _) => RunOnUiThread(() =>
                {
                    if (CanUseNativePlayer()) { PublishNativePlayerState(); }
                });
                _mediaPlayer.VolumeChanged += (_, _) => RunOnUiThread(() =>
                {
                    if (CanUseNativePlayer()) { PublishNativePlayerState(); }
                });
                _mediaPlayer.ESAdded += (_, _) => RunOnUiThread(() =>
                {
                    if (CanUseNativePlayer()) { PublishNativePlayerState(); }
                });
                _mediaPlayer.ESDeleted += (_, _) => RunOnUiThread(() =>
                {
                    if (CanUseNativePlayer()) { PublishNativePlayerState(); }
                });
                _mediaPlayer.ESSelected += (_, _) => RunOnUiThread(() =>
                {
                    if (CanUseNativePlayer()) { PublishNativePlayerState(); }
                });

                _nativeVideoView = new VideoView
                {
                    BackColor = System.Drawing.Color.Black,
                    Dock = DockStyle.Fill,
                    Margin = Padding.Empty,
                    Padding = Padding.Empty,
                    MediaPlayer = _mediaPlayer
                };
                _nativeVideoView.MouseMove += (_, _) => ShowNativeControlsTemporarily();
                _nativeVideoView.MouseClick += (_, _) => ShowNativeControlsTemporarily();
                _nativePlayerPanel.Controls.Add(_nativeVideoView);
            }
            catch (Exception ex)
            {
                _nativeHasError = true;
                _nativeLastPlaybackError = "LibVLC could not be initialized.";
                AddNativeDiagnostic("Error", "player", $"LibVLC initialization failed: {ex.Message}");
                Log.Error(ex, "Failed to initialize LibVLC native player");
            }

            _nativeOverlayServices = CreateNativeOverlayServices(BlazorWebView.Services);

            _nativePlayerOverlay = new BlazorWebView
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                Height = ScaleNativeOverlayHeight(StandardNativeOverlayHeight),
                HostPage = "wwwroot\\native-player-overlay.html",
                Services = _nativeOverlayServices,
                Visible = true
            };
            _nativePlayerOverlay.BlazorWebViewInitialized += (_, args) =>
            {
                DisableWebViewZoom(args.WebView);
                args.WebView.DefaultBackgroundColor = System.Drawing.Color.Transparent;
                args.WebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            };
            _nativePlayerOverlay.RootComponents.Add<Components.Player.NativePlayerOverlay>("#app");
            _nativePlayerOverlay.MouseMove += (_, _) => ShowNativeControls();
            _nativePlayerOverlay.MouseClick += (_, _) => ShowNativeControls();
            _nativePlayerPanel.Controls.Add(_nativePlayerOverlay);

            _nativePlayerStateTimer.Tick += (_, _) =>
            {
                WakeNativeControlsFromMousePosition();
                PublishNativePlayerState();
                EnsureNativePlayerOverlayFront();
            };
            _nativePlayerStateTimer.Start();

            _nativePlayerOverlayHideTimer.Tick += (_, _) => HideNativeControlsIfPlaying();
            _nativePlayerOverlayAnimationTimer.Tick += (_, _) => AnimateNativeOverlayHeight();
            _nativeLastCursorPosition = Cursor.Position;
            PublishNativePlayerState("Ready");
        }

        private ServiceProvider CreateNativeOverlayServices(IServiceProvider appServices)
        {
            var services = new ServiceCollection();
            services.AddWindowsFormsBlazorWebView();
            _ = services.AddLocalization();
            services.AddSingleton(_nativePlayerBridge);
            services.AddSingleton(appServices.GetRequiredService<ThemeService>());
            services.AddSingleton(appServices.GetRequiredService<AppState>());
#if DEBUG
            services.AddBlazorWebViewDeveloperTools();
#endif
            return services.BuildServiceProvider();
        }

        private void WireNativePlayerBridge()
        {
            _nativePlayerBridge.BoundsRequested += (_, request) => RunOnUiThread(() => SetNativePlayerBounds(request));
            _nativePlayerBridge.OverlayTitleRequested += (_, title) => RunOnUiThread(() =>
            {
                _nativePlayerOverlayTitle = title;
                PublishNativePlayerState();
            });
            _nativePlayerBridge.ClearRequested += (_, _) => RunOnUiThread(ClearNativePlayerSurface);
            _nativePlayerBridge.PageNavigationRequested += (_, _) => RunOnUiThread(PrepareNativePlayerForPageNavigation);
            _nativePlayerBridge.HideRequested += (_, _) => RunOnUiThread(HideNativePlayerSurface);
            _nativePlayerBridge.OpenRequested += (_, request) => RunOnUiThread(() => OpenNativeSource(request));
            _nativePlayerBridge.PlayPauseRequested += (_, _) => RunOnUiThread(() => { ShowNativeControls(); ToggleNativePlayPause(); });
            _nativePlayerBridge.StopRequested += (_, _) => RunOnUiThread(() => { ShowNativeControls(); StopNativePlayback(); });
            _nativePlayerBridge.ReconnectRequested += (_, _) => RunOnUiThread(() => { ShowNativeControls(); ReconnectNativePlayback(); });
            _nativePlayerBridge.SeekRequested += (_, milliseconds) => RunOnUiThread(() => { ShowNativeControls(); SeekNativePlayer(milliseconds); });
            _nativePlayerBridge.SeekRelativeRequested += (_, milliseconds) => RunOnUiThread(() => { ShowNativeControls(); SeekNativePlayerRelative(milliseconds); });
            _nativePlayerBridge.VolumeRequested += (_, volume) => RunOnUiThread(() => { ShowNativeControls(); SetNativeVolume(volume); });
            _nativePlayerBridge.NetworkCachingRequested += (_, milliseconds) => RunOnUiThread(() => { ShowNativeControls(); ChangeNativeNetworkCaching(milliseconds); });
            _nativePlayerBridge.MuteRequested += (_, _) => RunOnUiThread(() => { ShowNativeControls(); ToggleNativeMute(); });
            _nativePlayerBridge.FullscreenRequested += (_, _) => RunOnUiThread(() => { ShowNativeControls(); ToggleNativePlayerFullscreen(); });
            _nativePlayerBridge.SubtitleTrackRequested += (_, trackId) => RunOnUiThread(() => { ShowNativeControls(); SelectNativeSubtitleTrack(trackId); });
            _nativePlayerBridge.AudioTrackRequested += (_, trackId) => RunOnUiThread(() => { ShowNativeControls(); SelectNativeAudioTrack(trackId); });
            _nativePlayerBridge.DiagnosticsVisibilityRequested += (_, isVisible) => RunOnUiThread(() =>
            {
                _nativeDiagnosticsVisible = isVisible;
                ShowNativeControls();
                PublishNativePlayerState();
            });
            _nativePlayerBridge.TrackPickerVisibilityRequested += (_, isVisible) => RunOnUiThread(() =>
            {
                _nativeTrackPickerVisible = isVisible;
                ShowNativeControls();
                PublishNativePlayerState();
            });
            _nativePlayerBridge.AppOverlayVisibilityRequested += (_, isVisible) => RunOnUiThread(() =>
            {
                _nativeAppOverlayVisible = isVisible;
                if (isVisible)
                {
                    ShowNativeControls();
                }
                else
                {
                    UpdateNativeOverlayHeight(_currentNativeMedia is not null);
                }

                ApplyNativePlayerZOrder();
            });
            _nativePlayerBridge.PlayerOverlayExpansionRequested += (_, isExpanded) => RunOnUiThread(() =>
            {
                _nativePlayerOverlayExpanded = isExpanded;
                if (isExpanded)
                {
                    ShowNativeControls();
                }
                else
                {
                    UpdateNativeOverlayHeight(_currentNativeMedia is not null);
                }
            });
        }

        private void SetNativePlayerBounds(PlayerBoundsRequest request)
        {
            if (_nativePlayerPanel is null)
            {
                return;
            }

            if (!request.IsVisible || request.Width <= 2 || request.Height <= 2)
            {
                HideNativePlayerSurface();
                return;
            }

            EnsureNativePlayerSurfaceAttached();
            var previousChromeLayout = GetNativeChromeLayout(_nativePlaybackMode == PlaybackMode.Live);
            _nativePlayerSlotCssWidth = request.Width;

            var scaleX = request.ViewportWidth > 0
                ? BlazorWebView.ClientSize.Width / request.ViewportWidth
                : 1d;
            var scaleY = request.ViewportHeight > 0
                ? BlazorWebView.ClientSize.Height / request.ViewportHeight
                : 1d;
            _nativeOverlayScaleY = Math.Max(1d, scaleY);

            var left = BlazorWebView.Left + (int)Math.Ceiling(request.Left * scaleX);
            var top = BlazorWebView.Top + (int)Math.Ceiling(request.Top * scaleY);
            var right = BlazorWebView.Left + (int)Math.Floor((request.Left + request.Width) * scaleX);
            var bottom = BlazorWebView.Top + (int)Math.Floor((request.Top + request.Height) * scaleY);

            var bounds = new Rectangle(
                left,
                top,
                Math.Max(1, right - left),
                Math.Max(1, bottom - top));
            if (_nativePlaybackMode == PlaybackMode.Live
                && !_nativePlayerIsFullscreen
                && bounds.Width > 6
                && bounds.Height > 6)
            {
                bounds.Inflate(-1, -1);
            }

            _nativePlayerWindowedBounds = bounds;
            _nativePlayerPanel.Bounds = _nativePlayerIsFullscreen
                ? GetNativePlayerFullscreenBounds()
                : bounds;
            ApplyNativePlayerSurfaceBackground();
            _nativePlayerPanel.Visible = true;
            ApplyNativePlayerZOrder();
            PositionNativePlayerOverlay();
            EnsureNativePlayerOverlayFront();
            var currentChromeLayout = GetNativeChromeLayout(_nativePlaybackMode == PlaybackMode.Live);
            if (previousChromeLayout != currentChromeLayout)
            {
                if (currentChromeLayout == PlayerChromeLayout.MiniLive)
                {
                    _nativeDiagnosticsVisible = false;
                    _nativeTrackPickerVisible = false;
                }

                SnapNativeOverlayHeightToCurrentLayout();
                PublishNativePlayerState();
            }
        }

        private void HideNativePlayerSurface()
        {
            if (_nativePlayerPanel is not null)
            {
                _nativePlayerPanel.Visible = false;
            }
            _nativeTrackPickerVisible = false;
            _nativePlayerOverlayExpanded = false;
            _nativePlayerIsFullscreen = false;
        }

        private void ClearNativePlayerSurface()
        {
            if (_nativePlayerDisposing)
            {
                return;
            }

            try
            {
                _mediaPlayer?.Stop();
            }
            catch { }

            _currentNativeMedia?.Dispose();
            _currentNativeMedia = null;
            _nativeStreamContext = null;
            _nativePlayerSource = string.Empty;
            _nativePlayerOverlayTitle = string.Empty;
            _nativePlaybackMode = PlaybackMode.Live;
            _nativeReconnectCount = 0;
            _nativeLastKnownVodLengthMilliseconds = 0;
            _nativePendingStartSeekMilliseconds = null;
            _nativeLastBufferingPercent = -1;
            _nativeIsPlaying = false;
            _nativeIsBuffering = false;
            _nativeHasError = false;
            _nativeIsFinished = false;
            _nativeDiagnosticsVisible = false;
            _nativeTrackPickerVisible = false;
            _nativePlayerOverlayExpanded = false;
            _nativeLastPlaybackError = string.Empty;
            _nativeControlsVisible = true;
            ClearNativeDiagnostics();
            HideNativePlayerSurface();
            PublishNativePlayerState("Ready");
        }

        private void PrepareNativePlayerForPageNavigation()
        {
            if (_nativePlayerDisposing)
            {
                return;
            }

            _nativeIsPlaying = false;
            _nativeIsBuffering = false;
            _nativeHasError = false;
            _nativeIsFinished = false;
            _nativeDiagnosticsVisible = false;
            _nativeTrackPickerVisible = false;
            _nativePlayerIsFullscreen = false;
            _nativeLastPlaybackError = string.Empty;
            _nativePlayerSource = string.Empty;
            _nativePlayerOverlayTitle = string.Empty;
            _nativeStreamContext = null;
            _nativePendingStartSeekMilliseconds = null;
            _nativeControlsVisible = true;
            try { _nativePlayerOverlayHideTimer.Stop(); } catch { }
            try { _nativePlayerOverlayAnimationTimer.Stop(); } catch { }
            HideNativePlayerForShutdown();
            try { _mediaPlayer?.Stop(); } catch { }
            try { _currentNativeMedia?.Dispose(); } catch { }
            _currentNativeMedia = null;
            ClearNativeDiagnostics();
            try { _nativePlayerBridge.Publish(PlayerSnapshot.Empty with { StatusText = "Ready" }); } catch { }
        }

        private void ToggleNativePlayerFullscreen()
        {
            if (_nativePlayerPanel is null)
            {
                return;
            }

            _nativePlayerIsFullscreen = !_nativePlayerIsFullscreen;
            _nativePlayerPanel.Bounds = _nativePlayerIsFullscreen
                ? GetNativePlayerFullscreenBounds()
                : _nativePlayerWindowedBounds ?? _nativePlayerPanel.Bounds;
            ApplyNativePlayerSurfaceBackground();
            _nativePlayerPanel.Visible = true;
            ApplyNativePlayerZOrder();
            PositionNativePlayerOverlay();
            EnsureNativePlayerOverlayFront();
            PublishNativePlayerState();
        }

        private Rectangle GetNativePlayerFullscreenBounds() =>
            new(0, 0, ClientSize.Width, ClientSize.Height);

        private void OpenNativeSource(OpenMediaRequest request, bool isReconnect = false)
        {
            if (!CanUseNativePlayer() || _libVlc is null || _mediaPlayer is null)
            {
                _nativeHasError = true;
                _nativeDiagnosticsVisible = true;
                PublishNativePlayerState("Native player unavailable");
                return;
            }

            var source = request.Source.Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(source))
            {
                PublishNativePlayerState("Select a stream");
                return;
            }

            try
            {
                EnsureNativePlayerSurfaceAttached();
                _nativeHasError = false;
                _nativeLastPlaybackError = string.Empty;
                _nativeDiagnosticsVisible = false;
                _nativeTrackPickerVisible = false;
                ClearNativeDiagnostics();
                _nativeIsPlaying = false;
                _nativeIsBuffering = true;
                _nativeLastBufferingPercent = -1;
                _nativeIsFinished = false;
                _currentNativeMedia?.Dispose();
                _currentNativeMedia = CreateNativeMedia(_libVlc, source);
                _nativePlaybackMode = request.PlaybackMode;
                _nativeStreamContext = request.StreamContext ?? PlaybackStreamContext.Unknown;
                _nativeLastKnownVodLengthMilliseconds = GetContextDurationMilliseconds(_nativeStreamContext, _nativePlaybackMode);
                _nativePendingStartSeekMilliseconds = GetPendingStartSeekMilliseconds(_nativeStreamContext, _nativePlaybackMode);
                _nativePlayerOverlayTitle = request.OverlayTitle ?? string.Empty;
                ApplyNativePlayerSurfaceBackground();
                _nativeNetworkCachingMilliseconds = Math.Clamp(request.NetworkCachingMilliseconds, 300, 5000);
                ApplyNativeMediaOptions(
                    _currentNativeMedia,
                    _nativePlaybackMode,
                    _nativeNetworkCachingMilliseconds,
                    _nativeStreamContext);
                _nativePlayerSource = source;
                if (!isReconnect)
                {
                    _nativeReconnectCount = 0;
                }

                AddNativeDiagnostic(
                    "Info",
                    "player",
                    $"{(isReconnect ? "Reconnecting" : "Opening")} {_nativePlaybackMode} {GetSafeNativeSourceLabel(source)}");

                ShowNativeControls();
                _mediaPlayer.Play(_currentNativeMedia);
                _nativeIsPlaying = true;
                EnsureNativePlayerOverlayFront();
                PublishNativePlayerState("Opening");
            }
            catch (Exception ex)
            {
                _nativeHasError = true;
                _nativeLastPlaybackError = ex.Message;
                _nativeDiagnosticsVisible = true;
                AddNativeDiagnostic("Error", "player", $"Open failed: {ex.Message}");
                PublishNativePlayerState($"Open failed: {ex.Message}");
            }
        }

        private static void ApplyNativeMediaOptions(
            Media media,
            PlaybackMode playbackMode,
            int networkCachingMilliseconds,
            PlaybackStreamContext? streamContext)
        {
            if (playbackMode == PlaybackMode.Live)
            {
                media.AddOption($":network-caching={networkCachingMilliseconds}");
                media.AddOption($":live-caching={networkCachingMilliseconds}");
                media.AddOption(":clock-jitter=0");
                media.AddOption(":clock-synchro=0");
                return;
            }

            media.AddOption(":input-fast-seek");
            media.AddOption(":network-caching=1000");
            media.AddOption(":file-caching=300");

            if (streamContext?.StartPositionSeconds > 0)
            {
                media.AddOption($":start-time={streamContext.StartPositionSeconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)}");
            }
        }

        private static Media CreateNativeMedia(LibVLC libVlc, string source)
        {
            if (Uri.TryCreate(source, UriKind.Absolute, out var uri) && !uri.IsFile)
            {
                return new Media(libVlc, uri.ToString(), FromType.FromLocation);
            }

            var path = Uri.TryCreate(source, UriKind.Absolute, out var fileUri) && fileUri.IsFile
                ? fileUri.LocalPath
                : Path.GetFullPath(source);

            return new Media(libVlc, path, FromType.FromPath);
        }

        private void ReconnectNativePlayback()
        {
            if (string.IsNullOrWhiteSpace(_nativePlayerSource))
            {
                PublishNativePlayerState("No source to reconnect");
                return;
            }

            _nativeReconnectCount++;
            AddNativeDiagnostic("Info", "player", $"Manual reconnect #{_nativeReconnectCount}");
            OpenNativeSource(
                new OpenMediaRequest(
                    _nativePlayerSource,
                    _nativePlaybackMode,
                    _nativeStreamContext,
                    _nativePlayerOverlayTitle,
                    _nativeNetworkCachingMilliseconds),
                isReconnect: true);
        }

        private void ChangeNativeNetworkCaching(int milliseconds)
        {
            var nextMilliseconds = Math.Clamp(milliseconds, 300, 5000);
            if (_nativePlaybackMode != PlaybackMode.Live)
            {
                _nativeNetworkCachingMilliseconds = nextMilliseconds;
                PublishNativePlayerState();
                return;
            }

            if (_nativeNetworkCachingMilliseconds == nextMilliseconds)
            {
                PublishNativePlayerState();
                return;
            }

            _nativeNetworkCachingMilliseconds = nextMilliseconds;
            AddNativeDiagnostic("Info", "player", $"Live cache changed to {nextMilliseconds} ms.");
            PublishNativePlayerState("Reconnecting with new cache");

            if (!string.IsNullOrWhiteSpace(_nativePlayerSource))
            {
                ReconnectNativePlayback();
            }
        }

        private void ToggleNativePlayPause()
        {
            if (_mediaPlayer is null)
            {
                return;
            }

            if (_nativeIsPlaying)
            {
                _mediaPlayer.SetPause(true);
                _nativeIsPlaying = false;
            }
            else if (_currentNativeMedia is not null)
            {
                _mediaPlayer.Play();
                _nativeIsPlaying = true;
            }

            PublishNativePlayerState();
        }

        private void StopNativePlayback()
        {
            _nativeIsPlaying = false;
            _nativeIsFinished = false;
            _mediaPlayer?.Stop();
            PublishNativePlayerState("Stopped");
        }

        private bool CanSeekNativePlayer()
        {
            return CanUseNativePlayer()
                && _mediaPlayer is not null
                && _nativePlaybackMode == PlaybackMode.Vod
                && GetNativeLengthMilliseconds() > 0;
        }

        private void SeekNativePlayer(long milliseconds)
        {
            if (_mediaPlayer is null || !CanSeekNativePlayer())
            {
                return;
            }

            _mediaPlayer.Time = Math.Clamp(milliseconds, 0, GetNativeLengthMilliseconds());
            PublishNativePlayerState();
        }

        private void SeekNativePlayerRelative(long offsetMilliseconds)
        {
            if (_mediaPlayer is null || !CanSeekNativePlayer())
            {
                return;
            }

            SeekNativePlayer(_mediaPlayer.Time + offsetMilliseconds);
        }

        private void ApplyPendingNativeStartSeek()
        {
            if (_nativePendingStartSeekMilliseconds is not { } startMilliseconds
                || _mediaPlayer is null
                || !CanSeekNativePlayer())
            {
                return;
            }

            _mediaPlayer.Time = Math.Clamp(startMilliseconds, 0, GetNativeLengthMilliseconds());
            _nativePendingStartSeekMilliseconds = null;
        }

        private void SetNativeVolume(int volume)
        {
            if (_mediaPlayer is null)
            {
                return;
            }

            _mediaPlayer.Volume = Math.Clamp(volume, 0, 100);
            PublishNativePlayerState();
        }

        private void ToggleNativeMute()
        {
            if (_mediaPlayer is null)
            {
                return;
            }

            _mediaPlayer.Mute = !_mediaPlayer.Mute;
            PublishNativePlayerState();
        }

        private void SelectNativeSubtitleTrack(int trackId)
        {
            _mediaPlayer?.SetSpu(trackId);
            PublishNativePlayerState();
        }

        private void SelectNativeAudioTrack(int trackId)
        {
            _mediaPlayer?.SetAudioTrack(trackId);
            PublishNativePlayerState();
        }

        private void PublishNativePlayerState(string? status = null)
        {
            if (!CanUseNativePlayer())
            {
                return;
            }

            if (_mediaPlayer is null)
            {
                var emptySnapshot = PlayerSnapshot.Empty with
                {
                    HasError = _nativeHasError,
                    StatusText = status ?? "Starting",
                    DiagnosticLines = GetNativeDiagnostics()
                };
                _nativePlayerBridge.Publish(emptySnapshot);
                UpdateNativeOverlayHeight(hasMedia: false);
                return;
            }

            if (status is null && DateTimeOffset.UtcNow - _nativeLastStatePublishedAt < TimeSpan.FromMilliseconds(200))
            {
                return;
            }

            var length = GetNativeLengthMilliseconds();
            var canSeek = CanSeekNativePlayer();
            var isLive = _nativePlaybackMode == PlaybackMode.Live;
            var time = Math.Clamp(_mediaPlayer.Time, 0, length > 0 ? length : long.MaxValue);
            var isPlaying = _nativeIsPlaying;
            if (_currentNativeMedia is null || !isPlaying || _nativeIsBuffering || _nativeHasError)
            {
                ShowNativeControls();
            }

            var snapshot = new PlayerSnapshot(
                PlaybackMode: _nativePlaybackMode,
                ChromeLayout: GetNativeChromeLayout(isLive),
                HasMedia: _currentNativeMedia is not null,
                IsLive: isLive,
                CanSeek: canSeek,
                IsPlaying: isPlaying,
                IsBuffering: _nativeIsBuffering,
                HasError: _nativeHasError,
                IsFinished: _nativeIsFinished,
                IsFullscreen: _nativePlayerIsFullscreen,
                IsMuted: _mediaPlayer.Mute,
                ControlsVisible: _nativeControlsVisible,
                Source: _nativePlayerSource,
                OverlayTitle: _nativePlayerOverlayTitle,
                ReturnUrl: _nativeStreamContext?.ReturnUrl ?? string.Empty,
                BackButtonLabel: _nativeStreamContext?.BackButtonLabel ?? string.Empty,
                NextItemUrl: _nativeStreamContext?.NextItemUrl ?? string.Empty,
                NextItemTitle: _nativeStreamContext?.NextItemTitle ?? string.Empty,
                StreamTypeLabel: GetNativeStreamTypeLabel(_nativePlayerSource, isLive),
                StatusText: status ?? GetNativeStatusText(),
                TimeMilliseconds: time,
                LengthMilliseconds: length,
                Volume: Math.Clamp(_mediaPlayer.Volume, 0, 100),
                NetworkCachingMilliseconds: _nativeNetworkCachingMilliseconds,
                ReconnectCount: _nativeReconnectCount,
                SelectedSubtitleTrackId: _mediaPlayer.Spu,
                SubtitleTracks: GetNativeSubtitleTracks(_mediaPlayer),
                SelectedAudioTrackId: _mediaPlayer.AudioTrack,
                AudioTracks: GetNativeAudioTracks(_mediaPlayer),
                DiagnosticsVisible: _nativeDiagnosticsVisible,
                DiagnosticLines: GetNativeDiagnostics());
            _nativePlayerBridge.Publish(snapshot);
            _nativeLastStatePublishedAt = DateTimeOffset.UtcNow;
            UpdateNativeOverlayHeight(_currentNativeMedia is not null);
        }

        private long GetNativeLengthMilliseconds()
        {
            var mediaLength = Math.Max(0, _mediaPlayer?.Length ?? 0);
            if (_nativePlaybackMode != PlaybackMode.Vod)
            {
                return mediaLength;
            }

            if (mediaLength > 0)
            {
                _nativeLastKnownVodLengthMilliseconds = Math.Max(_nativeLastKnownVodLengthMilliseconds, mediaLength);
            }

            return Math.Max(mediaLength, _nativeLastKnownVodLengthMilliseconds);
        }

        private static long GetContextDurationMilliseconds(PlaybackStreamContext? streamContext, PlaybackMode playbackMode)
        {
            if (playbackMode != PlaybackMode.Vod || streamContext?.DurationSeconds is not > 0)
            {
                return 0;
            }

            return (long)Math.Round(streamContext.DurationSeconds.Value * 1000);
        }

        private static long? GetPendingStartSeekMilliseconds(PlaybackStreamContext? streamContext, PlaybackMode playbackMode)
        {
            if (playbackMode != PlaybackMode.Vod || streamContext?.StartPositionSeconds is not > 0)
            {
                return null;
            }

            return (long)Math.Round(streamContext.StartPositionSeconds * 1000);
        }

        private static IReadOnlyList<TrackSnapshot> GetNativeSubtitleTracks(MediaPlayer mediaPlayer)
        {
            var descriptions = mediaPlayer.SpuDescription;
            if (descriptions is null || descriptions.Length == 0)
            {
                return Array.Empty<TrackSnapshot>();
            }

            return descriptions
                .Where(track => track.Id >= 0)
                .Select((track, index) => new TrackSnapshot(
                    track.Id,
                    string.IsNullOrWhiteSpace(track.Name) ? $"Subtitle {index + 1}" : track.Name))
                .ToArray();
        }

        private static IReadOnlyList<TrackSnapshot> GetNativeAudioTracks(MediaPlayer mediaPlayer)
        {
            var descriptions = mediaPlayer.AudioTrackDescription;
            if (descriptions is null || descriptions.Length == 0)
            {
                return Array.Empty<TrackSnapshot>();
            }

            return descriptions
                .Where(track => track.Id >= 0)
                .Select((track, index) => new TrackSnapshot(
                    track.Id,
                    string.IsNullOrWhiteSpace(track.Name) ? $"Audio {index + 1}" : track.Name))
                .ToArray();
        }

        private string GetNativeStatusText()
        {
            if (_nativeHasError)
            {
                return string.IsNullOrWhiteSpace(_nativeLastPlaybackError)
                    ? "Playback error"
                    : $"Playback error: {_nativeLastPlaybackError}";
            }

            if (_nativeIsBuffering)
            {
                return "Buffering";
            }

            if (_nativeIsPlaying)
            {
                return _nativePlaybackMode == PlaybackMode.Live ? "Live" : "Playing";
            }

            return _currentNativeMedia is null ? "Ready" : "Paused";
        }

        private PlayerChromeLayout GetNativeChromeLayout(bool isLive)
        {
            if (!isLive)
            {
                return PlayerChromeLayout.Vod;
            }

            var width = _nativePlayerPanel?.ClientSize.Width ?? ClientSize.Width;
            if (_nativePlayerIsFullscreen)
            {
                return PlayerChromeLayout.FullLive;
            }

            var responsiveWidth = _nativePlayerSlotCssWidth > 0 ? _nativePlayerSlotCssWidth : width;
            return responsiveWidth <= MiniLiveLayoutWidth
                ? PlayerChromeLayout.MiniLive
                : PlayerChromeLayout.FullLive;
        }

        private static string GetNativeStreamTypeLabel(string source, bool isLive)
        {
            var extension = GetNativeSourceExtension(source);
            var transport = extension switch
            {
                ".m3u8" => "Live",
                ".ts" => "TS",
                ".mkv" => "MKV",
                ".mp4" => "MP4",
                "" => Uri.TryCreate(source, UriKind.Absolute, out var uri) && !uri.IsFile ? "HTTP" : "File",
                _ => extension.TrimStart('.').ToUpperInvariant()
            };

            return isLive ? $"Live {transport}" : $"VOD {transport}";
        }

        private static string GetNativeSourceExtension(string source)
        {
            if (Uri.TryCreate(source, UriKind.Absolute, out var uri))
            {
                return Path.GetExtension(uri.AbsolutePath);
            }

            return Path.GetExtension(source);
        }

        private void AddNativeDiagnostic(string level, string module, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            var line = $"{DateTime.Now:HH:mm:ss} [{level}] {module}: {RedactSensitiveNativeValue(message)}";
            lock (_nativePlayerDiagnosticLock)
            {
                _nativePlayerDiagnostics.Enqueue(line);
                while (_nativePlayerDiagnostics.Count > 80)
                {
                    _nativePlayerDiagnostics.Dequeue();
                }
            }
        }

        private void ClearNativeDiagnostics()
        {
            lock (_nativePlayerDiagnosticLock)
            {
                _nativePlayerDiagnostics.Clear();
            }
        }

        private IReadOnlyList<string> GetNativeDiagnostics()
        {
            lock (_nativePlayerDiagnosticLock)
            {
                return _nativePlayerDiagnostics.ToArray();
            }
        }

        private string? GetLastNativeDiagnostic()
        {
            lock (_nativePlayerDiagnosticLock)
            {
                return _nativePlayerDiagnostics.LastOrDefault();
            }
        }

        private static string RedactSensitiveNativeValue(string value)
        {
            return Regex.Replace(value, @"https?://[^\s'\""]+", "[url]", RegexOptions.IgnoreCase);
        }

        private static string GetSafeNativeSourceLabel(string source)
        {
            if (Uri.TryCreate(source, UriKind.Absolute, out var uri) && !uri.IsFile)
            {
                return $"{uri.Scheme}://{uri.Host}/...";
            }

            return Path.GetFileName(source);
        }

        private void EnsureNativePlayerOverlayFront()
        {
            if (_nativeAppOverlayVisible)
            {
                ApplyNativePlayerZOrder();
                return;
            }

            if (_nativeVideoView is not null && !_nativeVideoView.IsDisposed)
            {
                _nativeVideoView.SendToBack();
            }

            if (_nativePlayerOverlay is not null && !_nativePlayerOverlay.IsDisposed)
            {
                _nativePlayerOverlay.BringToFront();
            }
        }

        private void ApplyNativePlayerZOrder()
        {
            if (_nativePlayerPanel is null || _nativePlayerPanel.IsDisposed)
            {
                return;
            }

            if (_nativeAppOverlayVisible)
            {
                _nativePlayerPanel.SendToBack();
                BlazorWebView.BringToFront();
                return;
            }

            if (_nativePlayerPanel.Visible)
            {
                _nativePlayerPanel.BringToFront();
                EnsureNativePlayerOverlayFront();
            }
        }

        private void ApplyNativePlayerSurfaceBackground()
        {
            var color = GetNativePlayerSurfaceBackgroundColor();

            if (_nativePlayerPanel is not null && !_nativePlayerPanel.IsDisposed)
            {
                _nativePlayerPanel.BackColor = color;
            }

            if (_nativeVideoView is not null && !_nativeVideoView.IsDisposed)
            {
                _nativeVideoView.BackColor = color;
            }
        }

        private System.Drawing.Color GetNativePlayerSurfaceBackgroundColor()
        {
            return System.Drawing.Color.Black;
        }

        private void UpdateNativeOverlayHeight(bool hasMedia)
        {
            var desiredHeight = hasMedia
                ? _nativeControlsVisible ? GetDesiredNativeOverlayHeight() : 0
                : ScaleNativeOverlayHeight(StandardNativeOverlayHeight);
            StartNativeOverlayHeightAnimation(desiredHeight);
        }

        private int GetDesiredNativeOverlayHeight()
        {
            if (_nativeAppOverlayVisible)
            {
                return ScaleNativeOverlayHeight(ExpandedNativeOverlayHeight);
            }

            if (_nativePlayerOverlayExpanded)
            {
                return ScaleNativeOverlayHeight(NextPromptNativeOverlayHeight);
            }

            if (_nativeHasError || _nativeDiagnosticsVisible)
            {
                return ScaleNativeOverlayHeight(ExpandedNativeOverlayHeight);
            }

            if (_nativeTrackPickerVisible)
            {
                return ScaleNativeOverlayHeight(TrackPickerNativeOverlayHeight);
            }

            return GetNativeChromeLayout(_nativePlaybackMode == PlaybackMode.Live) == PlayerChromeLayout.MiniLive
                ? ScaleNativeOverlayHeight(MiniLiveOverlayHeight)
                : ScaleNativeOverlayHeight(StandardNativeOverlayHeight);
        }

        private int ScaleNativeOverlayHeight(int logicalHeight)
        {
            if (logicalHeight <= 0)
            {
                return 0;
            }

            var scale = _nativeOverlayScaleY > 0
                ? _nativeOverlayScaleY
                : Math.Max(1d, DeviceDpi / 96d);
            return Math.Max(logicalHeight, (int)Math.Ceiling(logicalHeight * scale));
        }

        private void SnapNativeOverlayHeightToCurrentLayout()
        {
            if (_nativePlayerOverlay is null || _nativePlayerOverlay.IsDisposed)
            {
                return;
            }

            _nativePlayerOverlayAnimationTimer.Stop();
            var targetHeight = _currentNativeMedia is not null && _nativeControlsVisible
                ? GetDesiredNativeOverlayHeight()
                : 0;
            _nativeOverlayTargetHeight = targetHeight;
            _nativePlayerOverlay.Visible = targetHeight > 0;
            _nativePlayerOverlay.Height = targetHeight;
            PositionNativePlayerOverlay();
        }

        private void ShowNativeControlsTemporarily()
        {
            if (!CanUseNativePlayer())
            {
                return;
            }

            ShowNativeControls();
            ScheduleNativeControlsHide();
        }

        private void ShowNativeControls()
        {
            if (!CanUseNativePlayer())
            {
                return;
            }

            var wasVisible = _nativeControlsVisible;
            _nativeControlsVisible = true;
            UpdateNativeOverlayHeight(_currentNativeMedia is not null);
            EnsureNativePlayerOverlayFront();
            ScheduleNativeControlsHide();
            if (!wasVisible)
            {
                PublishNativePlayerState();
            }
        }

        private void ScheduleNativeControlsHide()
        {
            if (!CanUseNativePlayer())
            {
                _nativePlayerOverlayHideTimer.Stop();
                return;
            }

            _nativePlayerOverlayHideTimer.Stop();
            if (_nativeIsPlaying && _currentNativeMedia is not null)
            {
                _nativePlayerOverlayHideTimer.Start();
            }
        }

        private void HideNativeControlsIfPlaying()
        {
            if (!CanUseNativePlayer())
            {
                _nativePlayerOverlayHideTimer.Stop();
                return;
            }

            _nativePlayerOverlayHideTimer.Stop();
            if (IsMouseOverNativeControls())
            {
                ScheduleNativeControlsHide();
                return;
            }

            if (_nativeIsPlaying
                && _currentNativeMedia is not null
                && !_nativeIsBuffering
                && !_nativeHasError
                && !_nativeAppOverlayVisible
                && !_nativePlayerOverlayExpanded)
            {
                _nativeControlsVisible = false;
                PublishNativePlayerState();
                UpdateNativeOverlayHeight(hasMedia: true);
            }
        }

        private bool IsMouseOverNativePlayer()
        {
            if (_nativePlayerPanel is null || _nativePlayerPanel.IsDisposed)
            {
                return false;
            }

            var clientPoint = _nativePlayerPanel.PointToClient(Cursor.Position);
            return _nativePlayerPanel.ClientRectangle.Contains(clientPoint);
        }

        private bool IsMouseOverNativeControls()
        {
            if (_nativePlayerOverlay is null
                || _nativePlayerOverlay.IsDisposed
                || !_nativePlayerOverlay.Visible
                || _nativePlayerOverlay.Height <= 0)
            {
                return false;
            }

            var clientPoint = _nativePlayerOverlay.PointToClient(Cursor.Position);
            return _nativePlayerOverlay.ClientRectangle.Contains(clientPoint);
        }

        private void WakeNativeControlsFromMousePosition()
        {
            if (!CanUseNativePlayer() || _currentNativeMedia is null)
            {
                return;
            }

            var cursorPosition = Cursor.Position;
            var mouseMoved = cursorPosition != _nativeLastCursorPosition;
            _nativeLastCursorPosition = cursorPosition;

            if (mouseMoved && IsMouseOverNativePlayer())
            {
                ShowNativeControlsTemporarily();
            }
        }

        private void AnimateNativeOverlayHeight()
        {
            if (!CanUseNativePlayer() || _nativePlayerOverlay is null || _nativePlayerOverlay.IsDisposed)
            {
                _nativePlayerOverlayAnimationTimer.Stop();
                return;
            }

            var difference = _nativeOverlayTargetHeight - _nativePlayerOverlay.Height;
            if (difference == 0)
            {
                _nativePlayerOverlayAnimationTimer.Stop();
                return;
            }

            var step = Math.Max(2, Math.Abs(difference) / 7);
            if (Math.Abs(difference) <= step)
            {
                _nativePlayerOverlay.Height = _nativeOverlayTargetHeight;
                PositionNativePlayerOverlay();
                _nativePlayerOverlayAnimationTimer.Stop();
                return;
            }

            _nativePlayerOverlay.Height += Math.Sign(difference) * step;
            PositionNativePlayerOverlay();
        }

        private void StartNativeOverlayHeightAnimation(int targetHeight)
        {
            if (!CanUseNativePlayer() || _nativePlayerOverlay is null || _nativePlayerOverlay.IsDisposed)
            {
                return;
            }

            _nativeOverlayTargetHeight = targetHeight;
            _nativePlayerOverlay.Visible = targetHeight > 0;
            if (targetHeight == 0
                || targetHeight == ScaleNativeOverlayHeight(MiniLiveOverlayHeight)
                || _nativePlayerOverlay.Height == 0)
            {
                _nativePlayerOverlay.Height = targetHeight;
                PositionNativePlayerOverlay();
                _nativePlayerOverlayAnimationTimer.Stop();
                return;
            }

            if (_nativePlayerOverlay.Height == _nativeOverlayTargetHeight)
            {
                PositionNativePlayerOverlay();
                _nativePlayerOverlayAnimationTimer.Stop();
                return;
            }

            _nativePlayerOverlayAnimationTimer.Start();
        }

        private void PositionNativePlayerOverlay()
        {
            if (_nativePlayerPanel is null)
            {
                return;
            }

            if (_nativePlayerOverlay is not null && !_nativePlayerOverlay.IsDisposed)
            {
                _nativePlayerOverlay.Left = 0;
                _nativePlayerOverlay.Width = _nativePlayerPanel.ClientSize.Width;
                _nativePlayerOverlay.Top = Math.Max(0, _nativePlayerPanel.ClientSize.Height - _nativePlayerOverlay.Height);
            }
        }

        private void RunOnUiThread(Action action)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(action);
            }
            else
            {
                action();
            }
        }

        private bool CanUseNativePlayer()
        {
            return !_nativePlayerDisposing && !_isShuttingDown;
        }

        private void PrepareNativePlayerForShutdown()
        {
            if (_nativePlayerDisposing)
            {
                return;
            }

            _nativePlayerDisposing = true;
            _nativeIsPlaying = false;
            _nativeIsBuffering = false;
            try { _nativePlayerStateTimer.Stop(); } catch { }
            try { _nativePlayerOverlayHideTimer.Stop(); } catch { }
            try { _nativePlayerOverlayAnimationTimer.Stop(); } catch { }
            HideNativePlayerForShutdown();
            try { _nativePlayerBridge.Publish(PlayerSnapshot.Empty with { StatusText = "Closing" }); } catch { }
            try
            {
                if (_nativeVideoView is not null)
                {
                    _nativeVideoView.MediaPlayer = null;
                }
            }
            catch { }
            try { _mediaPlayer?.Stop(); } catch { }
        }

        private void HideNativePlayerForShutdown()
        {
            try
            {
                SuspendLayout();
                SetBlazorNativePlayerHidden(true);
                if (_nativePlayerOverlay is not null && !_nativePlayerOverlay.IsDisposed)
                {
                    _nativePlayerOverlay.Visible = false;
                    _nativePlayerOverlay.Enabled = false;
                }

                if (_nativeVideoView is not null && !_nativeVideoView.IsDisposed)
                {
                    _nativeVideoView.Visible = false;
                    _nativeVideoView.Enabled = false;
                }

                if (_nativePlayerPanel is not null && !_nativePlayerPanel.IsDisposed)
                {
                    _nativePlayerPanel.Visible = false;
                    _nativePlayerPanel.Enabled = false;
                    _nativePlayerPanel.SetBounds(-32000, -32000, 1, 1);
                    Controls.Remove(_nativePlayerPanel);
                }

                BlazorWebView.BringToFront();
                BlazorWebView.Refresh();
                Refresh();
            }
            catch { }
            finally
            {
                ResumeLayout(performLayout: true);
            }
        }

        private void EnsureNativePlayerSurfaceAttached()
        {
            if (_nativePlayerPanel is null || _nativePlayerPanel.IsDisposed)
            {
                return;
            }

            if (!Controls.Contains(_nativePlayerPanel))
            {
                Controls.Add(_nativePlayerPanel);
            }

            SetBlazorNativePlayerHidden(false);
            _nativePlayerPanel.Enabled = true;

            if (_nativeVideoView is not null && !_nativeVideoView.IsDisposed)
            {
                if (!_nativePlayerPanel.Controls.Contains(_nativeVideoView))
                {
                    _nativePlayerPanel.Controls.Add(_nativeVideoView);
                }

                _nativeVideoView.Enabled = true;
                _nativeVideoView.Visible = true;
                if (_mediaPlayer is not null && _nativeVideoView.MediaPlayer is null)
                {
                    _nativeVideoView.MediaPlayer = _mediaPlayer;
                }
            }

            if (_nativePlayerOverlay is not null && !_nativePlayerOverlay.IsDisposed)
            {
                if (!_nativePlayerPanel.Controls.Contains(_nativePlayerOverlay))
                {
                    _nativePlayerPanel.Controls.Add(_nativePlayerOverlay);
                }

                _nativePlayerOverlay.Enabled = true;
            }
        }

        private void SetBlazorNativePlayerHidden(bool isHidden)
        {
            try
            {
                var value = isHidden ? "true" : "false";
                _ = BlazorWebView.WebView.CoreWebView2?.ExecuteScriptAsync(
                    $"document.body.classList.toggle('native-player-host-hidden', {value});");
            }
            catch { }
        }

        private void DisposeNativePlayer()
        {
            PrepareNativePlayerForShutdown();
            try { _nativePlayerStateTimer.Stop(); } catch { }
            try { _nativePlayerOverlayHideTimer.Stop(); } catch { }
            try { _nativePlayerOverlayAnimationTimer.Stop(); } catch { }
            try { _currentNativeMedia?.Dispose(); } catch { }
            try { _currentNativeMedia = null; } catch { }
            try { _mediaPlayer?.Dispose(); } catch { }
            try { _mediaPlayer = null; } catch { }
            try { _libVlc?.Dispose(); } catch { }
            try { _libVlc = null; } catch { }
            try { _nativePlayerOverlay?.Dispose(); } catch { }
            try { _nativeOverlayServices?.Dispose(); } catch { }
            try { _nativeVideoView?.Dispose(); } catch { }
            try { _nativePlayerPanel?.Dispose(); } catch { }
        }

        private void InitializeBlazorWebView()
        {
            BlazorWebView.HostPage = "wwwroot/index.html";
            BlazorWebView.RootComponents.Add<Routes>("#app");

            void ConfigureCoreWebView()
            {
                if (IsDisposed || BlazorWebView.IsDisposed)
                {
                    return;
                }

                var core = BlazorWebView.WebView.CoreWebView2;
                if (core is null)
                {
                    return;
                }

                DisableWebViewZoom(BlazorWebView.WebView);
                core.AddHostObjectToScript("winFormHost", new WinFormInterop(this));

                var cacheRootPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    AssemblyInfo.Product!,
                    "Cache");
                Directory.CreateDirectory(cacheRootPath);
                core.SetVirtualHostNameToFolderMapping(
                    "cachefiles",
                    cacheRootPath,
                    Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
            }

            BlazorWebView.WebView.CoreWebView2InitializationCompleted += (s, e) =>
            {
                if (InvokeRequired)
                {
                    BeginInvoke(ConfigureCoreWebView);
                    return;
                }

                ConfigureCoreWebView();
            };
        }

        private static void DisableWebViewZoom(WebView2 webView)
        {
            if (webView.IsDisposed)
            {
                return;
            }

            void ApplyZoomLock()
            {
                if (webView.IsDisposed)
                {
                    return;
                }

                try
                {
                    webView.CoreWebView2.Settings.IsZoomControlEnabled = false;

                    if (Math.Abs(webView.ZoomFactor - LockedWebViewZoomFactor) > WebViewZoomTolerance)
                    {
                        webView.ZoomFactor = LockedWebViewZoomFactor;
                    }
                }
                catch (InvalidOperationException ex)
                {
                    Log.Debug(ex, "Could not disable WebView2 zoom before initialization completed.");
                }
                catch (COMException ex)
                {
                    Log.Debug(ex, "WebView2 runtime rejected zoom lock settings.");
                }
            }

            webView.ZoomFactorChanged += (_, _) =>
            {
                if (webView.IsDisposed)
                {
                    return;
                }

                try
                {
                    if (Math.Abs(webView.ZoomFactor - LockedWebViewZoomFactor) > WebViewZoomTolerance)
                    {
                        webView.ZoomFactor = LockedWebViewZoomFactor;
                    }
                }
                catch (InvalidOperationException ex)
                {
                    Log.Debug(ex, "Could not restore WebView2 zoom factor.");
                }
                catch (COMException ex)
                {
                    Log.Debug(ex, "WebView2 runtime rejected zoom factor restore.");
                }
            };

            if (webView.InvokeRequired)
            {
                try
                {
                    webView.BeginInvoke(ApplyZoomLock);
                }
                catch { }

                return;
            }

            ApplyZoomLock();
        }

        private void SetupWebViewEventBridge()
        {
            var field = typeof(BlazorWebView)
                .GetField("_webview", BindingFlags.NonPublic | BindingFlags.Instance);
            if (field?.GetValue(BlazorWebView) is WebView2 webView)
            {
                webView.WebMessageReceived += (_, e) =>
                {
                    var json = e.WebMessageAsJson;
                    if (json.Contains("__bwv"))
                    {
                        // Internal BlazorWebView message - ignore
                        return;
                    }
                    // Handle your app-level messages
                    string? msg = e.TryGetWebMessageAsString();
                    if (!string.IsNullOrWhiteSpace(msg))
                    {
                        msg = msg.Trim('"');
                        if (msg == "ShowContent")
                        {
                            Invoke(() => ShowContent());
                        }
                        else if (msg == "HideContent")
                        {
                            Invoke(() => HideContent());
                        }
                    }
                };
            }
        }

        private async Task InitializeDevTools()
        {
            var webViewField = BlazorWebView.GetType()
                .GetField("_webview", BindingFlags.NonPublic | BindingFlags.Instance);

            if (webViewField == null)
            {
                _ = MessageBox.Show("WebView2 instance not found in BlazorWebView.");
                return;
            }

            if (webViewField.GetValue(BlazorWebView) is not WebView2 webView2Control)
            {
                _ = MessageBox.Show("WebView2 control is null.");
                return;
            }

            await OpenDevToolsWhenWebViewReadyAsync(webView2Control);
        }

        private static Task OpenDevToolsWhenWebViewReadyAsync(WebView2 webView2Control)
        {
            if (webView2Control.IsDisposed)
            {
                return Task.CompletedTask;
            }

            void OpenDevTools()
            {
                if (webView2Control.IsDisposed)
                {
                    return;
                }

                try
                {
                    webView2Control.CoreWebView2?.OpenDevToolsWindow();
                }
                catch (InvalidOperationException ex)
                {
                    Log.Debug(ex, "Could not open WebView2 DevTools.");
                }
                catch (COMException ex)
                {
                    Log.Debug(ex, "Could not open WebView2 DevTools.");
                }
            }

            if (webView2Control.InvokeRequired)
            {
                try
                {
                    webView2Control.BeginInvoke(OpenDevTools);
                }
                catch { }

                return Task.CompletedTask;
            }

            if (webView2Control.CoreWebView2 is not null)
            {
                OpenDevTools();
                return Task.CompletedTask;
            }

            webView2Control.CoreWebView2InitializationCompleted += (_, _) =>
            {
                if (webView2Control.InvokeRequired)
                {
                    try
                    {
                        webView2Control.BeginInvoke(OpenDevTools);
                    }
                    catch { }
                    return;
                }

                OpenDevTools();
            };
            return Task.CompletedTask;
        }

        public void ToggleFullScreen()
        {
            if (FormBorderStyle != FormBorderStyle.None)
            {
                // Save current state
                _previousBorderStyle = FormBorderStyle;
                _previousBounds = Bounds;
                _wasMaximized = WindowState == FormWindowState.Maximized;

                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                FormBorderStyle = _previousBorderStyle;
                Bounds = _previousBounds;
                WindowState =
                    _wasMaximized ? FormWindowState.Maximized : FormWindowState.Normal;
            }

            _ = BlazorWebView.WebView
            .ExecuteScriptAsync(
                "onFullScreenChanged(" + (IsFullScreen ? "true" : "false") + ");");
        }

        private async void OnLoad(object sender, EventArgs e)
        {
            var dbContext = BlazorWebView.Services.GetRequiredService<AppDbContext>();
            await dbContext.Database.MigrateAsync();
#if DEBUG
            await InitializeDevTools();
#endif

            _themeService = BlazorWebView.Services.GetRequiredService<ThemeService>();
            _themeService.OnThemeChanged += OnThemeChanged;
            _appState = BlazorWebView.Services.GetRequiredService<AppState>();
            await _appState.InitializeAsync();
            if (_appState.Preferences is not null)
            {
                RestoreMainWindowPlacement(_appState.Preferences);
                _themeService.SetThemeFromPreferences(
                    _appState.Preferences.ThemeName,
                    _appState.Preferences.AppearanceMode,
                    _appState.Preferences.DarkTheme);
            }
            OnThemeChanged();

            SetStartupStatus("Starting WinIPTV...");

            _appState.HostShutdownRequested += async () =>
            {
                try
                {
                    await StopPlayerAsync();
                    await InvokeAsync(Close);
                }
                catch { }
            };

            _startupInitializationComplete = true;
            TryDismissStartupSplash();
        }

        private static void TrySetWebViewBackground(
            BlazorWebView blazorWebView,
            System.Drawing.Color color)
        {
            if (blazorWebView.IsDisposed)
            {
                return;
            }

            if (blazorWebView.InvokeRequired)
            {
                try
                {
                    blazorWebView.BeginInvoke(() => TrySetWebViewBackground(blazorWebView, color));
                }
                catch { }
                return;
            }

            static void TryApplyBackground(WebView2 webView, System.Drawing.Color backgroundColor)
            {
                try
                {
                    webView.DefaultBackgroundColor = backgroundColor;
                }
                catch (InvalidCastException ex)
                {
                    Log.Debug(ex, "WebView2 runtime does not support DefaultBackgroundColor.");
                }
                catch (NotImplementedException ex)
                {
                    Log.Debug(ex, "WebView2 runtime does not implement DefaultBackgroundColor.");
                }
                catch (COMException ex)
                {
                    Log.Debug(ex, "WebView2 runtime rejected DefaultBackgroundColor.");
                }
            }

            FieldInfo? field =
                typeof(BlazorWebView)
                .GetField("_webview", BindingFlags.NonPublic | BindingFlags.Instance);
            if (field?.GetValue(blazorWebView) is WebView2 webView)
            {
                if (webView.CoreWebView2 != null)
                {
                    TryApplyBackground(webView, color);
                }
                else
                {
                    webView.CoreWebView2InitializationCompleted += (_, _) =>
                    {
                        if (webView.IsDisposed)
                        {
                            return;
                        }

                        if (webView.InvokeRequired)
                        {
                            try
                            {
                                webView.BeginInvoke(() => TryApplyBackground(webView, color));
                            }
                            catch { }
                            return;
                        }

                        TryApplyBackground(webView, color);
                    };
                }
            }
        }

        private System.Drawing.Color? GetThemeBackgroundColor()
        {
            if (_themeService != null)
            {
                var theme = _themeService!.CurrentTheme;
                var bkgndColorValue =
                    _themeService!.IsDarkMode
                    ? theme.PaletteDark.Background : theme.PaletteLight.Background;
                return
                    System.Drawing.Color
                        .FromArgb(bkgndColorValue.A, bkgndColorValue.R,
                            bkgndColorValue.G, bkgndColorValue.B);
            }
            return null;
        }

        private void OnThemeChanged()
        {
            if (_themeService != null && _appState?.Preferences != null)
            {
                _appState.Preferences.DarkTheme = _themeService.IsDarkMode;
            }

            var bgColor = GetThemeBackgroundColor();
            if (bgColor != null)
            {
                TrySetWebViewBackground(BlazorWebView, bgColor.Value);
                BackColor = bgColor.Value;
                BlazorWebView.BackColor = bgColor.Value;
                OverlayPanel.BackColor = bgColor.Value;
                ApplyNativePlayerSurfaceBackground();
            }

            if (_themeService != null)
            {
                TrySetTitleBarTheme(Handle, _themeService.IsDarkMode);
            }
        }

        private static void TrySetTitleBarTheme(IntPtr handle, bool isDarkMode)
        {
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            {
                return;
            }

            var value = isDarkMode ? 1 : 0;
            var attribute = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18362)
                ? DWMWA_USE_IMMERSIVE_DARK_MODE
                : DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1;
            _ = DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int));
        }

        private async void OnClosed(object sender, FormClosedEventArgs e)
        {
            try
            {
                if (_appState != null)
                {
                    if (_appState.Preferences is not null)
                    {
                        SaveMainWindowPlacement(_appState.Preferences);
                    }
                    await _appState.SavePreferencesAsync();
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to save preferences during shutdown");
            }
            finally
            {
                DisposeNativePlayer();
                _startupSplash?.Dispose();
                _startupSplash = null;
            }
        }

        private void OnResizeEnd(object sender, EventArgs e) => HasResized?.Invoke();

        private void RestoreMainWindowPlacement(AppUserPreferences preferences)
        {
            if (preferences.MainWindowLeft is not int left
                || preferences.MainWindowTop is not int top
                || preferences.MainWindowWidth is not int width
                || preferences.MainWindowHeight is not int height)
            {
                return;
            }

            var restoredBounds = new Rectangle(
                left,
                top,
                Math.Max(width, MinimumSize.Width),
                Math.Max(height, MinimumSize.Height));

            if (IsVisibleOnAnyScreen(restoredBounds))
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = restoredBounds;
            }

            if (preferences.MainWindowMaximized)
            {
                WindowState = FormWindowState.Maximized;
            }

            _currentWindowState = WindowState;
            _lastNonMinimizedWindowState =
                WindowState == FormWindowState.Minimized ? FormWindowState.Normal : WindowState;
        }

        private void SaveMainWindowPlacement(AppUserPreferences preferences)
        {
            var wasFullScreen = FormBorderStyle == FormBorderStyle.None;
            var wasMinimized = WindowState == FormWindowState.Minimized;
            var wasMaximized =
                wasFullScreen
                    ? _wasMaximized
                    : WindowState == FormWindowState.Maximized
                      || (wasMinimized && _lastNonMinimizedWindowState == FormWindowState.Maximized);
            var bounds =
                wasFullScreen
                    ? _previousBounds
                    : WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            preferences.MainWindowLeft = bounds.Left;
            preferences.MainWindowTop = bounds.Top;
            preferences.MainWindowWidth = bounds.Width;
            preferences.MainWindowHeight = bounds.Height;
            preferences.MainWindowMaximized = wasMaximized;
        }

        private static bool IsVisibleOnAnyScreen(Rectangle bounds) =>
            Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds));

        private void OnBlazorWebViewSizeChanged(object sender, EventArgs e)
        {
            OverlayPanel.SetBounds(0, 65, BlazorWebView.Width, BlazorWebView.Height - 65);
        }

        private async void OnFormClosing(object? sender, FormClosingEventArgs e)
        {
            _startupSplash?.BeginClose();

            if (_isShuttingDown)
            {
                return; // already shutting down — don't run again
            }
            _isShuttingDown = true;
            e.Cancel = true; // prevent the form from closing immediately
            PrepareNativePlayerForShutdown();

            IEpgCacheService? epgCacheService = null;
            try
            {
                epgCacheService = BlazorWebView.Services.GetService<IEpgCacheService>();
                var appState = BlazorWebView.Services.GetService<AppState>();
                appState?.TriggerShutdown();

                await BlazorWebView.WebView.CoreWebView2.ExecuteScriptAsync(
                    "window.showShutdownOverlay()"); // JS to show overlay
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Ignoring WebView cleanup error during shutdown");
            }

            // now shut down background services
            await Task.Run(async () =>
            {
                try
                {
                    if (epgCacheService != null)
                    {
                        await epgCacheService.StopAsync();
                    }
                }
                catch { }

                Thread.Sleep(1000); // optional buffer time
            });

            // after cleanup, close the form
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(Close);
                }
                else
                {
                    Close();
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to close main form after shutdown cleanup");
                Application.ExitThread();
            }
        }
    }
}
