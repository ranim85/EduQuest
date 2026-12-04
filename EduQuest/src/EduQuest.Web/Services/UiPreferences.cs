using EduQuest.Contracts;
using Microsoft.JSInterop;

namespace EduQuest.Web.Services;

/// <summary>
/// Applies document-level presentation: language + reading direction (Arabic is right-to-left) and the
/// child's accessibility options, as classes on &lt;html&gt; so every screen (and the CSS) follows them.
/// </summary>
public sealed class UiPreferences(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;
    private AccessibilityDto _current = new(false, false, false, false);

    public AccessibilityDto Accessibility => _current;

    private async ValueTask<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/ui.js");

    public async Task ApplyLanguageAsync(Lang lang) =>
        await (await ModuleAsync()).InvokeVoidAsync("setLanguage", lang switch { Lang.Ar => "ar", Lang.En => "en", _ => "fr" },
            lang == Lang.Ar ? "rtl" : "ltr");

    public async Task ApplyAccessibilityAsync(AccessibilityDto? options)
    {
        _current = options ?? new AccessibilityDto(false, false, false, false);
        await (await ModuleAsync()).InvokeVoidAsync("setAccessibility", new
        {
            dyslexia = _current.DyslexiaFriendlyFont,
            contrast = _current.HighContrast,
            reduceMotion = _current.ReduceMotion,
            largeText = _current.LargeText
        });
    }

    public Task ResetAccessibilityAsync() => ApplyAccessibilityAsync(null);

    public async Task DownloadTextAsync(string fileName, string text, string mime = "application/json") =>
        await (await ModuleAsync()).InvokeVoidAsync("downloadText", fileName, text, mime);

    public async Task<string?> ReadFileAsync(string inputId) =>
        await (await ModuleAsync()).InvokeAsync<string?>("readFileText", inputId);

    public async ValueTask DisposeAsync()
    {
        if (_module is null) return;
        try { await _module.DisposeAsync(); } catch (JSDisconnectedException) { }
    }
}
