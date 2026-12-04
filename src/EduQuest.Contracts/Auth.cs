namespace EduQuest.Contracts;

/// <summary>Self-registration is allowed for parents and teachers; administrators are configured server-side.</summary>
public sealed record RegisterRequest(string Email, string Password, string DisplayName, AccountKind Kind = AccountKind.Parent);

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthResponse(string Token, DateTime ExpiresAtUtc, Guid AccountId, string DisplayName, string Email, AccountKind Role);
