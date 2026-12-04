namespace EduQuest.Contracts;

public sealed record PlayerSummaryDto(
    Guid Id,
    string DisplayName,
    int Age,
    string AgeBand,
    Lang Language,
    int Level,
    int Coins,
    int TotalStars,
    string AvatarColor,
    IReadOnlyList<EquippedDto> Equipped);

public sealed record CreatePlayerRequest(string DisplayName, int Age, Lang Language, string AvatarColor);

public sealed record UpdatePlayerSettingsRequest(
    string DisplayName,
    int Age,
    Lang Language,
    DifficultyMode Difficulty,
    int DailyLimitMinutes,
    string AvatarColor,
    AccessibilityDto? Accessibility = null);

/// <summary>Per-child accessibility options applied by the client (font, contrast, motion, text size).</summary>
public sealed record AccessibilityDto(bool DyslexiaFriendlyFont, bool HighContrast, bool ReduceMotion, bool LargeText);

public sealed record PlayerSettingsDto(
    Guid Id,
    string DisplayName,
    int Age,
    Lang Language,
    DifficultyMode Difficulty,
    int DailyLimitMinutes,
    string AvatarColor,
    AccessibilityDto Accessibility);

public sealed record EquippedDto(SlotKind Slot, string Code);

public sealed record StationStateDto(int Index, bool IsUnlocked, int BestStars);

public sealed record ZoneStateDto(
    string Code,
    string Name,
    string Description,
    string Emoji,
    SubjectKind Subject,
    int RequiredLevel,
    int RequiredKeys,
    bool HasKey,
    bool IsUnlocked,
    int CurrentDifficulty,
    int TotalStars,
    int MaxStars,
    IReadOnlyList<StationStateDto> Stations);

/// <summary>Everything the game screen needs in one round-trip.</summary>
public sealed record GameStateDto(
    Guid PlayerId,
    string DisplayName,
    int Age,
    string AgeBand,
    Lang Language,
    string AvatarColor,
    int Level,
    int Xp,
    int XpLevelStart,
    int XpNextLevel,
    int Coins,
    int TotalStars,
    int StreakDays,
    bool DailyChestAvailable,
    int AchievementsUnlocked,
    int AchievementsTotal,
    int PlaytimeMinutesToday,
    int DailyLimitMinutes,
    bool IsPlaytimeLocked,
    IReadOnlyList<string> WorldCoinsCollectedToday,
    int WorldCoinsMaxPerDay,
    IReadOnlyList<EquippedDto> Equipped,
    IReadOnlyList<ZoneStateDto> Zones,
    int KeysEarned,
    int KeysTotal,
    int DailyQuestProgress,
    int DailyQuestTarget,
    bool DailyQuestDone,
    RecommendationDto? Recommended,
    AccessibilityDto Accessibility,
    IReadOnlyList<AssignmentProgressDto> Assignments,
    int ReviewsDueToday);

/// <summary>A classroom homework as seen by one student.</summary>
public sealed record AssignmentProgressDto(Guid Id, string Title, SubjectKind Subject, int Done, int Target, DateOnly DueDate);

/// <summary>The station the guide beam points to (balances subjects, see Player.RecommendNext).</summary>
public sealed record RecommendationDto(string ZoneCode, string ZoneName, int StationIndex, SubjectKind Subject);

public sealed record PlaytimeRequest(int Seconds);

public sealed record PlaytimeStatusDto(int MinutesToday, int DailyLimitMinutes, bool IsLocked);

public sealed record DailyChestResultDto(int CoinsEarned, int StreakDays, int Coins, IReadOnlyList<AchievementDto> NewAchievements);

public sealed record CollectCoinRequest(string Key);

public sealed record CollectCoinResultDto(bool Collected, int Coins, int CollectedToday, int MaxPerDay);
