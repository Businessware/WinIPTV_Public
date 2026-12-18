// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.ComponentModel;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using WinIPTV.Components;
using WinIPTV.Domain;
using WinIPTV.Extensions;

namespace WinIPTV.Services
{
    public sealed class AppState
    {
        private NavigationManager _navigationManager = default!;
        private readonly ILogger<AppState> _logger;
        private readonly ICrudRepository<AppUserPreferences> _preferencesRepo;
        private readonly ICrudRepository<LiveCategory> _liveCategoriesRepo;
        private readonly ICrudRepository<VodCategory> _vodCategoriesRepo;
        private readonly ICrudRepository<SeriesCategory> _seriesCategoriesRepo;

        public event Action? HostShutdownRequested;
        public event Action? ShutdownRequested;
        public event Action? CurrentServiceChanged;
        public event Action? CurrentServiceSettingsChanged;
        public event Action? CurrentUserChanged;
        public event Action? UserPreferencesChanged;
        public event Action? BusyStatusChanged;
        public event Action? UserAuthenticationChanged;
        public event Action? UserAuthenticationCompleted;
        public event Action? SubscriptionInfoChanged;
        public event Action? LiveCategorySelectionChanged;
        public event Action? LiveStreamSelectionChanged;
        public event Action? VodCategorySelectionChanged;
        public event Action? VodStreamSelectionChanged;
        public event Action? SeriesCategorySelectionChanged;
        public event Action? SeriesItemSelectionChanged;
        public event Action? PageUrlChanged;
        public event Action? PageRefreshed;
        public event Action? ViewResized;

        public bool IsShuttingDown { get; private set; }

        public void TriggerHostShutdown()
        {
            if (!IsShuttingDown)
            {
                IsShuttingDown = true;
                HostShutdownRequested?.Invoke();
            }
        }

        public void TriggerShutdown()
        {
            if (!IsShuttingDown)
            {
                IsShuttingDown = true;
                ShutdownRequested?.Invoke();
            }
        }

        public Task InitializeAsync(NavigationManager navigationManager)
        {
            _navigationManager = navigationManager;
            return Task.CompletedTask;
        }

        public AppState(
            ILogger<AppState> logger,
            ICrudRepository<AppUserPreferences> preferencesRepo,
            ICrudRepository<LiveCategory> liveCategoriesRepo,
            ICrudRepository<VodCategory> vodCategoriesRepo,
            ICrudRepository<SeriesCategory> seriesCategoriesRepo)
        {
            _logger = logger;
            _preferencesRepo = preferencesRepo;
            _liveCategoriesRepo = liveCategoriesRepo;
            _vodCategoriesRepo = vodCategoriesRepo;
            _seriesCategoriesRepo = seriesCategoriesRepo;

            LiveCategorySelection.PropertyChanged += OnLiveCategorySelectionPropertyChanged;
            LiveStreamSelection.PropertyChanged += OnLiveStreamSelectionPropertyChanged;
            VodCategorySelection.PropertyChanged += OnVodCategorySelectionPropertyChanged;
            VodStreamSelection.PropertyChanged += OnVodStreamSelectionPropertyChanged;
            SeriesCategorySelection.PropertyChanged += OnSeriesCategorySelectionPropertyChanged;
            SeriesItemSelection.PropertyChanged += OnSeriesItemSelectionPropertyChanged;
        }

        private void OnLiveCategorySelectionPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            NotifyStateChanged(LiveCategorySelectionChanged);
        }

        private void OnLiveStreamSelectionPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            NotifyStateChanged(LiveStreamSelectionChanged);
        }

        private void OnVodCategorySelectionPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            NotifyStateChanged(VodCategorySelectionChanged);
        }

        private void OnVodStreamSelectionPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            NotifyStateChanged(VodStreamSelectionChanged);
        }

        private void OnSeriesCategorySelectionPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            NotifyStateChanged(SeriesCategorySelectionChanged);
        }

        private void OnSeriesItemSelectionPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            NotifyStateChanged(SeriesItemSelectionChanged);
        }

        public Task<LiveCategory> GetLiveCategory(StreamCategory.DefaultCategory categoryType)
        {
            var serviceId = CurrentService?.Id ?? 0;
            var category = _liveCategoriesRepo.StreamAllAsync()
                .First(category =>
                    category.IptvServiceAccountId == serviceId
                    && category.CategoryId == categoryType.ToString());
            return Task.FromResult(category);
        }

        public Task<VodCategory> GetVodCategory(VodCategory.DefaultVodCategory categoryType)
        {
            var serviceId = CurrentService?.Id ?? 0;
            var category = _vodCategoriesRepo.StreamAllAsync()
                .First(category =>
                    category.IptvServiceAccountId == serviceId
                    && category.CategoryId == categoryType.ToString());
            return Task.FromResult(category);
        }

        public Task<SeriesCategory> GetSeriesCategory(SeriesCategory.DefaultSeriesCategory categoryType)
        {
            var serviceId = CurrentService?.Id ?? 0;
            var category = _seriesCategoriesRepo.StreamAllAsync()
                .First(category =>
                    category.IptvServiceAccountId == serviceId
                    && category.CategoryId == categoryType.ToString());
            return Task.FromResult(category);
        }

        public async Task InitializeAsync()
        {
            if (_preferences == null)
            {
                _preferences = (await _preferencesRepo.GetAllAsync()).FirstOrDefault();
                if (_preferences == null)
                {
                    _preferences = new();
                    await _preferencesRepo.AddAsync(_preferences);
                    _preferences = (await _preferencesRepo.GetAllAsync()).First();
                }
            }
        }

        private string _pageUrl = "/";
        public string PageUrl
        {
            get => _pageUrl;
            set
            {
                if (_pageUrl != value)
                {
                    _pageUrl = value;
                    NotifyStateChanged(PageUrlChanged);
                }
            }
        }

        public void NavigateTo(string pageUrl)
        {
            _navigationManager.NavigateTo(pageUrl, forceLoad: false);
            PageUrl = pageUrl;
        }

        public void RefreshPage()
        {
            var currentUri = _navigationManager.Uri;
            _navigationManager.NavigateTo(currentUri, forceLoad: true);
            NotifyStateChanged(PageRefreshed);
        }

        public BusyStatus BusyStatus { get; private set; } = BusyStatus.Reset(null);
        public void SetBusyStatus(BusyStatus busyStatus)
        {
            if (BusyStatus.Component == null)
            {
                BusyStatus = busyStatus;
                NotifyStateChanged(BusyStatusChanged);
            }
            else
            {
                if (busyStatus.Component == BusyStatus.Component)
                {
                    bool isBusy = BusyStatus.IsBusy;
                    BusyStatus = busyStatus;
                    if (!BusyStatus.IsBusy && isBusy)
                    {
                        BusyStatus = BusyStatus.Reset(null);
                        NotifyStateChanged(BusyStatusChanged);
                    }
                }
            }
            if (!BusyStatus.IsBusy)
            {
                BusyStatus.Component = null;
            }
        }

        private IptvServiceAccount? _currentService;
        public IptvServiceAccount? CurrentService
        {
            get => _currentService;
            set
            {
                if (_currentService != value)
                {
                    _currentService = value;
                    NotifyStateChanged(CurrentServiceChanged);
                    NotifyStateChanged(CurrentUserChanged);
                }
            }
        }

        public IptvServiceAccount? CurrentUser
        {
            get => CurrentService;
            set => CurrentService = value;
        }

        public void NotifyCurrentServiceSettingsChanged() =>
            NotifyStateChanged(CurrentServiceSettingsChanged);

        private AppUserPreferences? _preferences;
        public AppUserPreferences? Preferences
        {
            get => _preferences;
            set
            {
                if (_preferences != value)
                {
                    _preferences = value;
                    NotifyStateChanged(UserPreferencesChanged);
                }
            }
        }

        public bool IsBusy => BusyStatus.IsBusy;

        private bool _isUserAuthenticated;
        public bool IsUserAuthenticated
        {
            get => _isUserAuthenticated;
            set
            {
                if (_isUserAuthenticated != value)
                {
                    _isUserAuthenticated = value;
                    NotifyStateChanged(UserAuthenticationChanged);
                }
            }
        }

        private bool _authenticationCompleted;
        public bool AuthenticationCompleted
        {
            get => _authenticationCompleted;
            set
            {
                if (_authenticationCompleted != value)
                {
                    _authenticationCompleted = value;
                    NotifyStateChanged(UserAuthenticationCompleted);
                }
            }
        }

        private SubscriptionInfo? _subscriptionInfo;
        public SubscriptionInfo? SubscriptionInfo
        {
            get => _subscriptionInfo;
            set
            {
                if (_subscriptionInfo != value)
                {
                    _subscriptionInfo = value;
                    NotifyStateChanged(SubscriptionInfoChanged);
                }
            }
        }

        public LiveCategorySelection LiveCategorySelection { get; } = new();
        public LiveStreamSelection LiveStreamSelection { get; } = new();
        public VodCategorySelection VodCategorySelection { get; } = new();
        public VodStreamSelection VodStreamSelection { get; } = new();
        public SeriesCategorySelection SeriesCategorySelection { get; } = new();
        public SeriesItemSelection SeriesItemSelection { get; } = new();

        private Rectangle _viewRectangle = new();
        public Rectangle ViewRectangle
        {
            get => _viewRectangle;
            set
            {
                if (!_viewRectangle.IsSameSize(value))
                {
                    _viewRectangle = value;
                    if (!_viewRectangle.IsEmpty)
                    {
                        NotifyStateChanged(ViewResized);
                    }
                }
                else
                {
                    _viewRectangle = value;
                }
            }
        }

        public void ResetAuthentication()
        {
            _authenticationCompleted = false;
            _isUserAuthenticated = false;
            CurrentService = null;
            SubscriptionInfo = null;
            LiveCategorySelection.Category = null;
            LiveCategorySelection.CategoryFilter = null;
            LiveStreamSelection.Stream = null;
            LiveStreamSelection.StreamFilter = null;
            VodCategorySelection.Category = null;
            VodCategorySelection.CategoryFilter = null;
            VodStreamSelection.Stream = null;
            VodStreamSelection.StreamFilter = null;
            SeriesCategorySelection.Category = null;
            SeriesCategorySelection.CategoryFilter = null;
            SeriesItemSelection.Series = null;
            SeriesItemSelection.SeriesFilter = null;
        }

        public void ResetPreferences() => _preferences?.Reset();

        private static void NotifyStateChanged(Action? action) => action?.Invoke();

        public async Task SavePreferencesAsync()
        {
            if (_preferences != null)
            {
                await _preferencesRepo.ReplaceAsync(_preferences);
            }
        }
    }
}
