using EduQuest.Contracts;
using Microsoft.JSInterop;

namespace EduQuest.Web.Services;

/// <summary>Sound effects and read-aloud (Web Speech API) for children who cannot read yet.</summary>
public sealed class GameAudio(IJSRuntime js, BrowserStorage storage) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    public bool Muted { get; private set; }

    private async ValueTask<IJSObjectReference> ModuleAsync()
    {
        if (_module is null)
        {
            _module = await js.InvokeAsync<IJSObjectReference>("import", "./js/audio.js");
            Muted = await storage.GetAsync("eduquest.muted") == "1";
            await _module.InvokeVoidAsync("setMuted", Muted);
        }
        return _module;
    }

    public async Task PlayAsync(string effect)
    {
        try { await (await ModuleAsync()).InvokeVoidAsync("play", effect); }
        catch (JSException) { /* audio is best effort */ }
    }

    public async Task SpeakAsync(string text, Lang lang)
    {
        try { await (await ModuleAsync()).InvokeVoidAsync("speak", text, lang.ToString()); }
        catch (JSException) { }
    }

    public async Task StopSpeakingAsync()
    {
        try { await (await ModuleAsync()).InvokeVoidAsync("stopSpeaking"); }
        catch (JSException) { }
    }

    public async Task ToggleMuteAsync()
    {
        var module = await ModuleAsync();
        Muted = !Muted;
        await module.InvokeVoidAsync("setMuted", Muted);
        await storage.SetAsync("eduquest.muted", Muted ? "1" : "0");
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); } catch (JSDisconnectedException) { }
        }
    }
}
