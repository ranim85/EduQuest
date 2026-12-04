using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Application.Mapping;
using EduQuest.Contracts;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;

namespace EduQuest.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
}

public sealed class AuthService(
    IAccountRepository accounts,
    IPasswordHasher hasher,
    ITokenService tokens,
    IUnitOfWork uow,
    IClock clock,
    IAdminDirectory? admins = null) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        ValidatePassword(request.Password);
        if (request.Kind == AccountKind.Admin)
            throw new ForbiddenException("Administrator accounts cannot be self-registered.");

        var email = Account.NormalizeEmail(request.Email);
        if (await accounts.GetByEmailAsync(email, ct) is not null)
            throw new ConflictException("account.email_taken", "An account already exists for this e-mail.");

        var role = request.Kind == AccountKind.Teacher ? AccountRole.Teacher : AccountRole.Parent;
        var account = Account.Create(email, request.DisplayName, hasher.Hash(request.Password), clock.UtcNow, role);
        ApplyAdminDirectory(account);
        accounts.Add(account);
        await uow.SaveChangesAsync(ct);
        return Issue(account);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var account = await accounts.GetByEmailAsync(Account.NormalizeEmail(request.Email), ct);
        // Same message whatever failed, to avoid user enumeration.
        if (account is null || !hasher.Verify(request.Password ?? string.Empty, account.PasswordHash))
            throw new UnauthorizedException("Invalid e-mail or password.");

        if (ApplyAdminDirectory(account)) await uow.SaveChangesAsync(ct);
        return Issue(account);
    }

    /// <summary>Administrators are listed in configuration; the role is (re)applied at each sign-in.</summary>
    private bool ApplyAdminDirectory(Account account)
    {
        if (admins is null || account.Role == AccountRole.Admin || !admins.IsAdmin(account.Email)) return false;
        account.PromoteTo(AccountRole.Admin);
        return true;
    }

    private AuthResponse Issue(Account account)
    {
        var token = tokens.Issue(account);
        return new AuthResponse(token.Token, token.ExpiresAtUtc, account.Id, account.DisplayName, account.Email, account.Role.ToContract());
    }

    internal static void ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw ValidationException.For("password", "Password must be at least 8 characters and contain letters and digits.");
    }
}
