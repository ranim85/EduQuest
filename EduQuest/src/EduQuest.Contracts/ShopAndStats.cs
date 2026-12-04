namespace EduQuest.Contracts;

public sealed record ShopItemDto(
    string Code,
    string Name,
    string Emoji,
    SlotKind Slot,
    RarityKind Rarity,
    int Price,
    int RequiredLevel,
    bool IsOwned,
    bool IsEquipped,
    bool CanAfford,
    bool IsLevelLocked);

public sealed record ShopDto(int Coins, int Level, IReadOnlyList<ShopItemDto> Items);

public sealed record PurchaseRequest(string Code);

public sealed record EquipRequest(string Code);

public sealed record UnequipRequest(SlotKind Slot);

public sealed record PurchaseResultDto(int Coins, IReadOnlyList<EquippedDto> Equipped, IReadOnlyList<AchievementDto> NewAchievements);

public sealed record AchievementDto(
    string Code,
    string Name,
    string Description,
    string Emoji,
    int RewardCoins,
    bool IsUnlocked,
    DateTime? UnlockedAtUtc);

public sealed record SubjectStatDto(SubjectKind Subject, int Sessions, int AccuracyPercent, int CurrentDifficulty);

public sealed record RecentSessionDto(DateTime CompletedAtUtc, string ZoneName, SubjectKind Subject, int Correct, int Total, int Stars);

/// <summary>Parent dashboard view of a child's learning.</summary>
public sealed record PlayerStatsDto(
    Guid PlayerId,
    string DisplayName,
    int Level,
    int TotalStars,
    int MaxStars,
    int SessionsCompleted,
    int AccuracyPercent,
    int PlaytimeMinutesToday,
    int DailyLimitMinutes,
    int StreakDays,
    IReadOnlyList<SubjectStatDto> Subjects,
    IReadOnlyList<RecentSessionDto> RecentSessions,
    IReadOnlyList<SkillStatDto> Skills,
    IReadOnlyList<ReviewItemDto> ReviewQueue,
    int ReviewsDueToday,
    int HintsUsed);

/// <summary>Mastery of one fine-grained skill. Status: "mastered", "progress" or "struggling".</summary>
public sealed record SkillStatDto(string Code, string Name, string Emoji, SubjectKind Subject, int Mastery, int Attempts, int AccuracyPercent, string Status);

public sealed record ReviewItemDto(string SkillCode, string SkillName, string Emoji, int Box, DateOnly DueDate);

/// <summary>Pushed in real time to the adults of an account (SignalR).</summary>
public sealed record LiveEventDto(
    string Kind,
    Guid PlayerId,
    string PlayerName,
    string? ZoneName,
    int Stars,
    int Correct,
    int Total,
    string? Detail,
    DateTime AtUtc);

public static class LiveEventKinds
{
    public const string ChallengeCompleted = "challenge_completed";
    public const string KeyEarned = "key_earned";
    public const string Achievement = "achievement";
    public const string LevelUp = "level_up";
    public const string QuestCompleted = "quest_completed";
    public const string PlaytimeLocked = "playtime_locked";
}

/// <summary>RFC 7807 problem payload as consumed by the client.</summary>
public sealed record ApiProblem(string? Title, string? Detail, int? Status, string? Code);
