namespace EduQuest.Contracts;

/// <summary>GDPR right of access: everything stored about an account and its child profiles.</summary>
public sealed record AccountExportDto(
    DateTime ExportedAtUtc,
    string Email,
    string DisplayName,
    AccountKind Role,
    DateTime CreatedAtUtc,
    IReadOnlyList<PlayerExportDto> Players);

public sealed record PlayerExportDto(
    PlayerSettingsDto Settings,
    int Level,
    int Xp,
    int Coins,
    int TotalStars,
    IReadOnlyList<string> Achievements,
    IReadOnlyList<string> OwnedAccessories,
    IReadOnlyList<SkillStatDto> Skills,
    IReadOnlyList<RecentSessionDto> Sessions);

/// <summary>GDPR right to erasure: the password is asked again to confirm.</summary>
public sealed record DeleteAccountRequest(string Password);
