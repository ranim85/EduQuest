using System.Text.Json;
using EduQuest.Contracts;

namespace EduQuest.Web.Services;

/// <summary>Holds the adult's JWT and role (persisted in localStorage) and the parental-gate state.</summary>
public sealed class AuthSession(BrowserStorage storage)
{
    private const string StorageKey = "eduquest.auth";

    public AuthResponse? Current { get; private set; }

    /// <summary>Set after the parent solved the parental gate; kept in memory only.</summary>
    public bool ParentGatePassed { get; set; }

    public bool IsAuthenticated => Current is not null && Current.ExpiresAtUtc > DateTime.UtcNow;

    public string? Token => IsAuthenticated ? Current!.Token : null;

    public AccountKind Role => Current?.Role ?? AccountKind.Parent;
    public bool IsTeacher => IsAuthenticated && Role is AccountKind.Teacher or AccountKind.Admin;
    public bool IsAdmin => IsAuthenticated && Role == AccountKind.Admin;

    public event Action? Changed;

    public async Task LoadAsync()
    {
        var json = await storage.GetAsync(StorageKey);
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            Current = JsonSerializer.Deserialize<AuthResponse>(json, ApiClient.JsonOptions);
            if (!IsAuthenticated) await LogoutAsync();
        }
        catch (JsonException)
        {
            await storage.RemoveAsync(StorageKey);
        }
    }

    public async Task SignInAsync(AuthResponse response)
    {
        Current = response;
        await storage.SetAsync(StorageKey, JsonSerializer.Serialize(response, ApiClient.JsonOptions));
        Changed?.Invoke();
    }

    public async Task LogoutAsync()
    {
        Current = null;
        ParentGatePassed = false;
        await storage.RemoveAsync(StorageKey);
        Changed?.Invoke();
    }
}
