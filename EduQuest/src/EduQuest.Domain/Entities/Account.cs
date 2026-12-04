using System.Net.Mail;
using EduQuest.Domain.Common;
using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Entities;

/// <summary>
/// An adult account. A parent manages family profiles, a teacher manages classrooms of student profiles,
/// an administrator curates the question bank. Children never have credentials of their own.
/// </summary>
public sealed class Account : Entity
{
    private Account() { } // EF Core

    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public AccountRole Role { get; private set; } = AccountRole.Parent;
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Profiles an account may own: a family vs. a whole school class.</summary>
    public int MaxProfiles => Role == AccountRole.Teacher ? 35 * MaxClassrooms : 6;

    public const int MaxClassrooms = 6;

    public static Account Create(string email, string displayName, string passwordHash, DateTime nowUtc,
        AccountRole role = AccountRole.Parent)
    {
        var normalized = NormalizeEmail(email);
        if (!MailAddress.TryCreate(normalized, out _))
            throw new DomainException(DomainErrors.InvalidEmail, "The e-mail address is not valid.");

        var name = (displayName ?? string.Empty).Trim();
        if (name.Length is < 2 or > 60)
            throw new DomainException(DomainErrors.InvalidName, "Display name must contain 2 to 60 characters.");

        return new Account
        {
            Email = normalized,
            DisplayName = name,
            PasswordHash = passwordHash,
            Role = Enum.IsDefined(role) ? role : AccountRole.Parent,
            CreatedAtUtc = nowUtc
        };
    }

    /// <summary>Only used by trusted bootstrapping (configuration-driven administrators).</summary>
    public void PromoteTo(AccountRole role) => Role = role;

    public static string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();
}
