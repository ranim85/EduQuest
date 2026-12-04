using Microsoft.JSInterop;

namespace EduQuest.Web.Services;

/// <summary>localStorage access through a lazily imported JS module.</summary>
public sealed class BrowserStorage(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    private async ValueTask<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/storage.js");

    public async ValueTask<string?> GetAsync(string key) => await (await ModuleAsync()).InvokeAsync<string?>("get", key);

    public async ValueTask SetAsync(string key, string value) => await (await ModuleAsync()).InvokeVoidAsync("set", key, value);

    public async ValueTask RemoveAsync(string key) => await (await ModuleAsync()).InvokeVoidAsync("remove", key);

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); } catch (JSDisconnectedException) { }
        }
    }
}
