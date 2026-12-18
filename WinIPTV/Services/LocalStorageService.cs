// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace WinIPTV.Services
{
    public class LocalStorageService
    {
        private IJSRuntime? _js;
        private ILogger _logger;

        public LocalStorageService(
            ILogger<LocalStorageService> logger)
        {
            _logger = logger;
        }

        public Task InitializeAsync(IJSRuntime js)
        {
            _js = js;
            return Task.CompletedTask;
        }

        public async Task ClearAsync()
        {
            await _js!.InvokeVoidAsync("localStorage.clear");
        }

        public async Task<string?> GetStringAsync(string key, string? defaultValue = null)
        {
            var stored = await _js!.InvokeAsync<string>("localStorage.getItem", key);
            return !string.IsNullOrEmpty(stored) ? stored : defaultValue;
        }

        public async Task<T> GetValueAsync<T>(string key, T defaultValue = default)
            where T : struct
        {
            var stored = await _js!.InvokeAsync<string>("localStorage.getItem", key);
            var value = defaultValue;
            if (!string.IsNullOrEmpty(stored))
            {
                try
                {
                    value = GenericStringConverter.FromString<T>(stored);
                }
                catch (Exception ex)
                {
                    _logger.LogError("{name}: Exception: {ex}", nameof(GetValueAsync), ex.Message);
                }
            }
            return value;
        }

        public async Task<T?> GetAsync<T>(string key, T? defaultValue = default)
            where T : class
        {
            var stored = await _js!.InvokeAsync<string>("localStorage.getItem", key);
            var value = defaultValue;
            if (!string.IsNullOrEmpty(stored))
            {
                try
                {
                    value = System.Text.Json.JsonSerializer.Deserialize<T>(stored)!;
                }
                catch {/*ignore*/}
            }
            return value;
        }

        public async Task SetStringAsync(string key, string value)
        {
            await _js!.InvokeVoidAsync("localStorage.setItem", key, value);
        }

        public async Task SetValueAsync<T>(string key, T value) where T : struct
        {
            await _js!.InvokeVoidAsync("localStorage.setItem", key, value.ToString());
        }

        public async Task SetAsync<T>(string key, T value) where T : class
        {
            var json = System.Text.Json.JsonSerializer.Serialize(value);
            await _js!.InvokeVoidAsync("localStorage.setItem", key, json);
        }
    }
}
