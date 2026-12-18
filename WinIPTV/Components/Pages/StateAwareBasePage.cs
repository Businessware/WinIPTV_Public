// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using WinIPTV.Properties;
using WinIPTV.Services;

namespace WinIPTV.Components.Pages
{
    public abstract class StateAwareBasePage : ComponentBase, IAsyncDisposable
    {
        [Inject]
        protected MainForm MainForm { get; set; } = default!;

        [Inject]
        protected AppState AppState { get; set; } = default!;

        [Inject]
        protected IJSRuntime JS { get; set; } = default!;

        protected Guid RefreshKey { get; set; } = Guid.NewGuid();
        protected abstract string PageTitle { get; }
        protected abstract string PageUrl { get; }

        protected virtual void OnInitializing() { }
        protected virtual void OnDisposing() { }
        protected virtual ValueTask OnDisposingAsync()
        {
            OnDisposing();
            return ValueTask.CompletedTask;
        }

        protected virtual Task OnAfterRenderingAsync(bool firstRender)
        {
            return Task.CompletedTask;
        }
        protected virtual void OnViewResizing() { }

        private void OnViewResized()
        {
            OnViewResizing();
            RefreshKey = Guid.NewGuid();
            StateHasChanged();
        }

        protected override void OnInitialized()
        {
            AppState.ViewResized += OnViewResized;
            InvokeAsync(() => MainForm.Text = $"{AssemblyInfo.Product}: {PageTitle}");
            OnInitializing();
        }

        public async ValueTask DisposeAsync()
        {
            AppState.ViewResized -= OnViewResized;
            await OnDisposingAsync();
            GC.SuppressFinalize(this);
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                await OnAfterRenderingAsync(firstRender);
            }
            else
            {
                await OnAfterRenderingAsync(firstRender);
                await Task.Delay(150);
                await JS.InvokeVoidAsync("showContent");
            }
        }
    }
}
