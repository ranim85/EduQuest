using EduQuest.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace EduQuest.Web.Services;

/// <summary>
/// Bridge between Blazor and the Three.js world (wwwroot/js/world.js).
/// C# → JS: init, state updates, avatar, celebration. JS → C#: callbacks on the component passed as DotNetObjectReference.
/// </summary>
public sealed class WorldInterop(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    private async ValueTask<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/world.js");

    public async Task InitAsync<T>(ElementReference canvas, DotNetObjectReference<T> callbacks, GameStateDto state) where T : class =>
        await (await ModuleAsync()).InvokeVoidAsync("init", canvas, callbacks, BuildConfig(state));

    public async Task UpdateStateAsync(GameStateDto state) =>
        await (await ModuleAsync()).InvokeVoidAsync("updateState", BuildConfig(state));

    public async Task SetAvatarAsync(string avatarColor, IEnumerable<EquippedDto> equipped) =>
        await (await ModuleAsync()).InvokeVoidAsync("setAvatar", avatarColor, ToJs(equipped));

    public async Task SetInputEnabledAsync(bool enabled) =>
        await (await ModuleAsync()).InvokeVoidAsync("setInputEnabled", enabled);

    public async Task CelebrateAsync(int stars) =>
        await (await ModuleAsync()).InvokeVoidAsync("celebrate", stars);

    public async Task TeleportAsync(string zoneCode) =>
        await (await ModuleAsync()).InvokeVoidAsync("teleportTo", zoneCode);

    public async Task DestroyAsync()
    {
        if (_module is null) return;
        try { await _module.InvokeVoidAsync("dispose"); }
        catch (JSDisconnectedException) { }
    }

    private static object ToJs(IEnumerable<EquippedDto> equipped) =>
        equipped.Select(e => new { slot = e.Slot.ToString(), code = e.Code }).ToArray();

    /// <summary>Plain JS-friendly object (strings instead of enums) consumed by world.js.</summary>
    private static object BuildConfig(GameStateDto s) => new
    {
        lang = s.Language.ToString(),
        reduceMotion = s.Accessibility.ReduceMotion,
        avatarColor = s.AvatarColor,
        equipped = ToJs(s.Equipped),
        collectedCoins = s.WorldCoinsCollectedToday,
        coinsMaxed = s.WorldCoinsCollectedToday.Count >= s.WorldCoinsMaxPerDay,
        keysEarned = s.KeysEarned,
        recommended = s.Recommended is null ? null : new { zone = s.Recommended.ZoneCode, index = s.Recommended.StationIndex },
        zones = s.Zones.Select(z => new
        {
            code = z.Code,
            name = z.Name,
            emoji = z.Emoji,
            unlocked = z.IsUnlocked,
            requiredLevel = z.RequiredLevel,
            requiredKeys = z.RequiredKeys,
            hasKey = z.HasKey,
            stations = z.Stations.Select(st => new { index = st.Index, unlocked = st.IsUnlocked, bestStars = st.BestStars }).ToArray()
        }).ToArray()
    };

    public async ValueTask DisposeAsync()
    {
        if (_module is null) return;
        try
        {
            await _module.InvokeVoidAsync("dispose");
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException) { }
    }
}
