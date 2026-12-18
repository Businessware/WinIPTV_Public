// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.EntityFrameworkCore;
using Microsoft.JSInterop;
using MudBlazor;
using WinIPTV.Components.Utils;
using WinIPTV.Domain;
using WinIPTV.Services;

namespace WinIPTV.Components.Lists
{
    public abstract class EntityVirtualListBase<TEntity> : ComponentBase, IDisposable
        where TEntity : Entity
    {
        [Inject] protected IJSRuntime JS { get; set; } = default!;
        [Inject] protected LocalStorageService LocalStorage { get; set; } = default!;

        // ========= Public Parameters (drop-in) =========

        [Parameter] public string? ControlBoxClass { get; set; }
        // Must be set by container
        [Parameter] public string ContainerClass { get; set; } = null!;

        [Parameter] public bool ShowControlBox { get; set; } = true;

        [Parameter] public EventCallback<TEntity?> OnItemSelected { get; set; }
        [Parameter] public EventCallback<string?> OnSearchUpdated { get; set; }

        [Parameter] public string? SearchText { get; set; }

        [Parameter] public MudBlazor.SelectionMode SelectionMode { get; set; } = MudBlazor.SelectionMode.SingleSelection;

        [Parameter] public string ListElementId { get; set; } = "entityList";
        [Parameter] public string ListContainerClass { get; set; } = "scrollable-list";
        [Parameter] public string ListClass { get; set; } = "extra-dense";
        [Parameter] public string ItemClass { get; set; } = "extra-dense";

        [Parameter] public int ItemHeight { get; set; } = 65;

        // Scroll monitor delay (ms)
        [Parameter] public int ScrollEndDelayMs { get; set; } = 250;

        // Enable/disable scroll tracking
        [Parameter] public bool EnableScrollTracking { get; set; } = true;

        // Optional: restore scroll position on first render
        [Parameter] public bool EnableScrollRestore { get; set; } = false;

        // Template for rendering each item
        [Parameter] public RenderFragment<TEntity>? ItemTemplate { get; set; }

        // ========= Internal state (used by the Razor component) =========

        protected ListControlBox ControlBox { get; set; } = default!;
        protected DotNetObjectReference<EntityVirtualListBase<TEntity>>? Self { get; private set; }

        protected bool IsScrolling { get; private set; }

        protected int ListHeight { get; private set; }
        protected int VisibleItemCount { get; private set; }

        protected VirtualList<TEntity> VirtualList { get; private set; } = default!;
        protected TEntity? SelectedItem { get; set; }
        protected TEntity? FocusedItem { get; private set; }
        protected int? FocusedItemIndex { get; private set; }
        protected bool IsListFocused { get; private set; }
        protected Virtualize<TEntity>? VirtualizeComponent { get; set; }
        protected string ListContainerCssClass =>
            BuildCssClass(
                ListContainerClass,
                "keyboard-aware-list",
                IsListFocused ? "keyboard-list-active" : null);

        private bool _canScrollToItem;
        private double _lastScrollPosition;

        // Gate prevents overlapping EF queries triggered by Virtualize
        private static readonly SemaphoreSlim LoadItemsGate = new(1, 1);

        // ========= Storage keys =========

        protected virtual string ScrollPosStorageKey => $"{ListElementId}.scrollPos";
        protected virtual string DataSetKeyStorageKey => $"{ListElementId}.dataSetKey";

        // ========= Extension points =========

        /// <summary>
        /// If the consuming component provides external state (AppState selection/filter),
        /// override this to copy it into SelectedItem / SearchText, etc.
        /// </summary>
        protected virtual void SyncFromExternalState() { }

        /// <summary>
        /// Must return the IQueryable used by the virtual list.
        /// Implemented by the concrete Razor component via QueryProvider.
        /// </summary>
        protected abstract IQueryable<TEntity> GetListItemQuery();

        public async Task RefreshDataAsync()
        {
            if (VirtualizeComponent is not null)
            {
                await VirtualizeComponent.RefreshDataAsync();
            }

            await InvokeAsync(StateHasChanged);
        }

        protected virtual string BuildDataSetKey(TEntity? selectedItem, string? filterText)
        {
            return DatasetKeyHelper.BuildKey(
                ListElementId,
                ("selectedId", selectedItem?.Id.ToString() ?? "(null)"),
                ("filter", filterText ?? "(null)")
            );
        }

        protected virtual bool IsSameItem(TEntity a, TEntity b) => a.Id == b.Id;

        // ========= IDisposable =========

        public void Dispose()
        {
            Self?.Dispose();
        }

        // ========= Lifecycle =========

        protected override Task OnParametersSetAsync()
        {
            SyncFromExternalState();
            return Task.CompletedTask;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender)
            {
                return;
            }

            IsScrolling = false;

            ListHeight = await JS.InvokeAsync<int>("sizeHelper.getElementHeightById", ListElementId);
            VisibleItemCount = Math.Max(1, ListHeight / ItemHeight);

            if (!EnableScrollTracking)
            {
                return;
            }

            Self = DotNetObjectReference.Create(this);

            await JS.InvokeVoidAsync(
                "scrollMonitor.attachById",
                ListElementId,
                Self,
                ScrollEndDelayMs);

            if (EnableScrollRestore)
            {
                var pos = await LocalStorage.GetValueAsync(ScrollPosStorageKey, 0);
                _lastScrollPosition = pos;

                if (pos > 0)
                {
                    await JS.InvokeVoidAsync("scrollHelper.setScrollTop", ListElementId, pos);
                }
            }

            RefreshIfCanScrollToItem(SelectedItem);
        }

        // ========= Query + Virtualize =========

        protected async ValueTask<ItemsProviderResult<TEntity>> LoadItems(ItemsProviderRequest request)
        {
            await LoadItemsGate.WaitAsync().ConfigureAwait(false);

            try
            {
                var query = GetListItemQuery();

                var page = await query
                    .Skip(request.StartIndex)
                    .Take(request.Count)
                    .ToListAsync();

                var listTotalCount = await query.CountAsync();

                VirtualList = new VirtualList<TEntity>(listTotalCount, request.StartIndex, page);

                return new ItemsProviderResult<TEntity>(page, listTotalCount);
            }
            finally
            {
                LoadItemsGate.Release();
            }
        }

        // ========= Selection + UI callbacks =========

        protected virtual async void OnSearchFilterUpdated(string filterText)
        {
            SearchText = filterText;

            await PersistDataSetKeyAsync();
            await OnSearchUpdated.InvokeAsync(filterText);

            RefreshIfCanScrollToItem(SelectedItem);
        }

        protected virtual async void OnShowSelection()
        {
            await ShowActiveItem();
            RefreshIfCanScrollToItem(SelectedItem);
        }

        protected virtual async Task SelectItemAsync(TEntity item)
        {
            SelectedItem = item;
            SetFocusedItem(item);
            await CommitSelectedItemAsync();
        }

        protected virtual async Task CommitSelectedItemAsync()
        {
            await PersistDataSetKeyAsync();
            await NotifySelectedItemChangedAsync();

            RefreshIfCanScrollToItem(SelectedItem);
        }

        protected virtual Task NotifySelectedItemChangedAsync()
            => OnItemSelected.InvokeAsync(SelectedItem);

        protected string GetItemCssClass(TEntity item)
        {
            return BuildCssClass(ItemClass);
        }

        protected string GetItemStyle()
        {
            return $"height: {ItemHeight}px; min-height: {ItemHeight}px; max-height: {ItemHeight}px; box-sizing: border-box; overflow: hidden;";
        }

        protected int GetItemKey(TEntity item)
        {
            return item.Id;
        }

        protected string GetItemFrameCssClass(TEntity item)
        {
            return BuildCssClass(
                "keyboard-list-item-frame",
                IsFocusedItem(item) ? "keyboard-focused-list-item" : null);
        }

        protected static string BuildCssClass(params string?[] classNames)
        {
            return string.Join(
                " ",
                classNames.Where(className => !string.IsNullOrWhiteSpace(className)));
        }

        protected void SetFocusedItem(TEntity? item, int? index = null)
        {
            FocusedItem = item;
            FocusedItemIndex = index;
        }

        protected bool IsFocusedItem(TEntity item)
            => FocusedItem is not null && IsSameItem(FocusedItem, item);

        protected async Task HandleListFocusIn()
        {
            IsListFocused = true;
            await EnsureFocusedItemAsync();
        }

        protected void HandleListFocusOut()
        {
            IsListFocused = false;
        }

        protected async Task HandleListKeyDown(KeyboardEventArgs e)
        {
            switch (e.Key)
            {
                case "ArrowUp":
                    await MoveFocusByAsync(-1);
                    break;
                case "ArrowDown":
                    await MoveFocusByAsync(1);
                    break;
                case "PageUp":
                    await MoveFocusByAsync(-Math.Max(1, VisibleItemCount));
                    break;
                case "PageDown":
                    await MoveFocusByAsync(Math.Max(1, VisibleItemCount));
                    break;
                case "Home":
                    await MoveFocusToAsync(0);
                    break;
                case "End":
                    await MoveFocusToEndAsync();
                    break;
                case "Enter":
                    await SelectFocusedItemAsync();
                    break;
            }
        }

        private async Task EnsureFocusedItemAsync()
        {
            var query = GetListItemQuery();
            var totalCount = await query.CountAsync();
            if (totalCount == 0)
            {
                SetFocusedItem(null);
                return;
            }

            if (FocusedItem is not null && IsItemInQueryList(FocusedItem))
            {
                StateHasChanged();
                return;
            }

            await SetFocusToVisibleItemAsync(totalCount);
        }

        private async Task MoveFocusByAsync(int offset)
        {
            var query = GetListItemQuery();
            var totalCount = await query.CountAsync();
            if (totalCount == 0)
            {
                return;
            }

            var currentIndex = await GetFocusIndexOrVisibleIndexAsync(totalCount);
            var nextIndex = Math.Clamp(currentIndex + offset, 0, totalCount - 1);
            await MoveFocusToAsync(nextIndex, totalCount);
        }

        private async Task MoveFocusToEndAsync()
        {
            var totalCount = await GetListItemQuery().CountAsync();
            if (totalCount == 0)
            {
                return;
            }

            await MoveFocusToAsync(totalCount - 1, totalCount);
        }

        private async Task MoveFocusToAsync(int index, int? knownTotalCount = null)
        {
            var query = GetListItemQuery();
            var totalCount = knownTotalCount ?? await query.CountAsync();
            if (totalCount == 0)
            {
                return;
            }

            var nextIndex = Math.Clamp(index, 0, totalCount - 1);
            var item = await query
                .Skip(nextIndex)
                .Take(1)
                .FirstOrDefaultAsync();

            if (item is null)
            {
                return;
            }

            SetFocusedItem(item, nextIndex);
            await SetSelectedItemVisible(nextIndex);
            StateHasChanged();
        }

        private async Task SelectFocusedItemAsync()
        {
            if (FocusedItem is null || !IsItemInQueryList(FocusedItem))
            {
                return;
            }

            SelectedItem = FocusedItem;
            await CommitSelectedItemAsync();

            StateHasChanged();
        }

        private async Task<int> GetFocusIndexOrVisibleIndexAsync(int totalCount)
        {
            if (FocusedItemIndex.HasValue)
            {
                return Math.Clamp(FocusedItemIndex.Value, 0, totalCount - 1);
            }

            if (FocusedItem is not null && IsItemInQueryList(FocusedItem))
            {
                var focusedIndex = QueryItemIndex(FocusedItem);
                return Math.Clamp(focusedIndex, 0, totalCount - 1);
            }

            return await GetFallbackFocusIndexAsync(totalCount);
        }

        private async Task SetFocusToVisibleItemAsync(int totalCount)
        {
            var visibleIndex = await GetVisibleStartIndexAsync(totalCount);
            var item = await GetListItemQuery()
                .Skip(visibleIndex)
                .Take(1)
                .FirstOrDefaultAsync();

            if (item is null)
            {
                SetFocusedItem(null);
                return;
            }

            SetFocusedItem(item, visibleIndex);
            StateHasChanged();
        }

        private async Task<int> GetFallbackFocusIndexAsync(int totalCount)
        {
            if (SelectedItem is not null && IsItemInQueryList(SelectedItem))
            {
                var selectedIndex = QuerySelectedItemIndex();
                return Math.Clamp(selectedIndex, 0, totalCount - 1);
            }

            return await GetVisibleStartIndexAsync(totalCount);
        }

        private async Task<int> GetVisibleStartIndexAsync(int totalCount)
        {
            var scrollPosition = await JS.InvokeAsync<double>("scrollHelper.saveScrollPosition", ListElementId);
            var visibleIndex = (int)(scrollPosition / ItemHeight);
            return Math.Clamp(visibleIndex, 0, totalCount - 1);
        }

        protected virtual async Task PersistDataSetKeyAsync()
        {
            var key = BuildDataSetKey(SelectedItem, SearchText);
            await LocalStorage.SetStringAsync(DataSetKeyStorageKey, key);
        }

        // ========= Scroll monitor callbacks =========

        [JSInvokable]
        public async Task OnScroll()
        {
            if (!EnableScrollTracking)
            {
                return;
            }

            IsScrolling = true;

            var scrollPosition = await JS.InvokeAsync<double>("scrollHelper.saveScrollPosition", ListElementId);

            _lastScrollPosition = scrollPosition;
            await LocalStorage.SetValueAsync(ScrollPosStorageKey, scrollPosition);
        }

        [JSInvokable]
        public Task OnScrollEnd()
        {
            IsScrolling = false;
            RefreshIfCanScrollToItem(SelectedItem);
            return Task.CompletedTask;
        }

        // ========= "Show selection" behavior =========

        protected async Task ShowActiveItem()
        {
            if (IsScrolling || VirtualList == null || SelectedItem == null)
            {
                return;
            }

            if (VirtualList.TotalCount == 0)
            {
                return;
            }

            if (IsSelectedItemInCurrentPage())
            {
                if (!await IsSelectedItemVisible())
                {
                    var selectedIndex = QuerySelectedItemIndex();
                    if (selectedIndex >= 0)
                    {
                        await SetSelectedItemVisible(selectedIndex);
                    }
                }
            }
            else
            {
                var selectedIndex = QuerySelectedItemIndex();
                await SetSelectedItemVisible(selectedIndex);
            }
        }

        protected bool IsSelectedItemInCurrentPage()
        {
            if (VirtualList is not null && SelectedItem is not null)
            {
                return VirtualList.Any(e => IsSameItem(e, SelectedItem));
            }

            return false;
        }

        protected bool IsItemInQueryList(TEntity? item)
        {
            if (item is null)
            {
                return false;
            }

            var query = GetListItemQuery();
            return query.Any(e => e.Id == item.Id);
        }

        protected int QuerySelectedItemIndex()
        {
            if (SelectedItem is null)
            {
                return -1;
            }

            return QueryItemIndex(SelectedItem);
        }

        protected int QueryItemIndex(TEntity item)
        {
            return GetListItemQuery()
                .Where(e => e.Id < item.Id)
                .Count();
        }

        protected async Task<bool> CanScrollToItem(TEntity? item)
        {
            var isVisible = await IsItemVisible(item);
            if (isVisible)
            {
                return false;
            }

            return IsItemInQueryList(item);
        }

        protected async Task<bool> IsItemVisible(TEntity? item)
        {
            if (!IsScrolling && VirtualList != null && item != null)
            {
                if (IsItemInQueryList(item))
                {
                    return await IsSelectedItemVisible();
                }
            }

            return false;
        }

        protected void RefreshIfCanScrollToItem(TEntity? item)
        {
            _canScrollToItem = item is not null && IsItemInQueryList(item);
            ControlBox?.SetEnabledState(_canScrollToItem);
        }

        protected async Task<bool> IsSelectedItemVisible()
        {
            if (VirtualList is null || SelectedItem is null || VirtualList.TotalCount == 0)
            {
                return false;
            }

            var firstVisibleIndex = await GetFirstVisibleIndex();
            if (firstVisibleIndex < 0)
            {
                return false;
            }

            for (int i = firstVisibleIndex; i < firstVisibleIndex + VisibleItemCount; i++)
            {
                if (i >= VirtualList.Count)
                {
                    break;
                }

                if (i < 0)
                {
                    continue;
                }

                if (IsSameItem(VirtualList[i], SelectedItem))
                {
                    return true;
                }
            }

            return false;
        }

        protected async Task<int> GetFirstVisibleIndex()
        {
            var scrollPosition = await JS.InvokeAsync<double>("scrollHelper.saveScrollPosition", ListElementId);

            int firstVisibleIndex;
            if (scrollPosition > _lastScrollPosition)
            {
                firstVisibleIndex = (int)(((scrollPosition + ItemHeight - 1) / ItemHeight) - VirtualList.StartIndex);
            }
            else
            {
                firstVisibleIndex = (int)((scrollPosition / ItemHeight) - VirtualList.StartIndex);
            }

            if (firstVisibleIndex < 0)
            {
                firstVisibleIndex = 0;
            }

            _lastScrollPosition = scrollPosition;
            return firstVisibleIndex;
        }

        protected async Task SetSelectedItemVisible(int selectedIndex)
        {
            if (selectedIndex < 0 || VirtualList is null || VirtualList.TotalCount == 0)
            {
                return;
            }

            var indexOffset = VisibleItemCount / 2;
            var scrollTop = selectedIndex * ItemHeight;

            if (selectedIndex >= VisibleItemCount + indexOffset ||
                selectedIndex <= VirtualList.TotalCount - indexOffset)
            {
                scrollTop -= indexOffset * ItemHeight;
            }

            await JS.InvokeVoidAsync("scrollHelper.setScrollTop", ListElementId, scrollTop);
        }
    }
}
