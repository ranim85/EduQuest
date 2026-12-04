using EduQuest.Contracts;
using EduQuest.Domain.Catalog;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using EduQuest.Domain.Rules;

namespace EduQuest.Application.Mapping;

/// <summary>Domain → wire contract mapping (hand-written: explicit, fast, no reflection).</summary>
public static class ContractMapper
{
    public static Lang ToContract(this GameLanguage language) => language switch
    {
        GameLanguage.English => Lang.En,
        GameLanguage.Arabic => Lang.Ar,
        _ => Lang.Fr
    };

    public static GameLanguage ToDomain(this Lang language) => language switch
    {
        Lang.En => GameLanguage.English,
        Lang.Ar => GameLanguage.Arabic,
        _ => GameLanguage.French
    };

    public static AccountKind ToContract(this AccountRole role) => role switch
    {
        AccountRole.Teacher => AccountKind.Teacher,
        AccountRole.Admin => AccountKind.Admin,
        _ => AccountKind.Parent
    };

    public static DifficultyMode ToContract(this DifficultyPreference p) => (DifficultyMode)(int)p;
    public static DifficultyPreference ToDomain(this DifficultyMode m) => (DifficultyPreference)(int)m;

    public static SubjectKind ToContract(this Subject s) => s switch
    {
        Subject.Math => SubjectKind.Math,
        Subject.Language => SubjectKind.Language,
        Subject.Logic => SubjectKind.Logic,
        Subject.Science => SubjectKind.Science,
        _ => SubjectKind.Mixed
    };

    public static Subject ToDomain(this SubjectKind s) => s switch
    {
        SubjectKind.Math => Subject.Math,
        SubjectKind.Language => Subject.Language,
        SubjectKind.Logic => Subject.Logic,
        SubjectKind.Science => Subject.Science,
        _ => Subject.Mixed
    };

    public static SlotKind ToContract(this AccessorySlot s) => (SlotKind)((int)s - 1);
    public static AccessorySlot ToDomain(this SlotKind s) => (AccessorySlot)((int)s + 1);
    public static RarityKind ToContract(this Rarity r) => (RarityKind)((int)r - 1);

    public static AccessibilityDto ToDto(this AccessibilityOptions a) =>
        new(a.DyslexiaFriendlyFont, a.HighContrast, a.ReduceMotion, a.LargeText);

    public static IReadOnlyList<EquippedDto> EquippedDtos(this Player player) =>
        player.EquippedItems.OrderBy(e => e.Slot).Select(e => new EquippedDto(e.Slot.ToContract(), e.Code)).ToList();

    public static PlayerSummaryDto ToSummary(this Player p) => new(
        p.Id, p.DisplayName, p.Age, AgePolicy.BandLabel(p.AgeBand, p.Language), p.Language.ToContract(),
        p.Level, p.Coins, p.TotalStars, p.AvatarColor, p.EquippedDtos());

    public static PlayerSettingsDto ToSettings(this Player p) => new(
        p.Id, p.DisplayName, p.Age, p.Language.ToContract(), p.DifficultyPreference.ToContract(), p.DailyLimitMinutes,
        p.AvatarColor, p.Accessibility.ToDto());

    public static GameStateDto ToGameState(this Player p, DateOnly today,
        IReadOnlyList<AssignmentProgressDto>? assignments = null)
    {
        assignments ??= [];
        var prioritySubjects = assignments.Where(a => a.Done < a.Target).Select(a => a.Subject.ToDomain())
            .SelectMany(s => s == Subject.Mixed ? [Subject.Math, Subject.Language, Subject.Logic, Subject.Science] : new[] { s })
            .ToHashSet();

        var zones = WorldCatalog.Zones.Select(zone => new ZoneStateDto(
            zone.Code,
            zone.Name.Get(p.Language),
            zone.Description.Get(p.Language),
            zone.Emoji,
            zone.Subject.ToContract(),
            zone.RequiredLevel,
            zone.RequiredKeys,
            p.HasKeyOf(zone),
            p.IsZoneUnlocked(zone),
            p.EffectiveDifficulty(zone.Subject),
            Enumerable.Range(0, zone.StationCount).Sum(i => p.StarsFor(zone.Code, i)),
            zone.StationCount * ProgressionRules.StarsPerStation,
            Enumerable.Range(0, zone.StationCount)
                .Select(i => new StationStateDto(i, p.IsStationUnlocked(zone, i), p.StarsFor(zone.Code, i)))
                .ToList())).ToList();

        var recommendation = p.RecommendNext(today, prioritySubjects);

        return new GameStateDto(
            p.Id, p.DisplayName, p.Age, AgePolicy.BandLabel(p.AgeBand, p.Language), p.Language.ToContract(), p.AvatarColor,
            p.Level, p.Xp,
            ProgressionRules.XpRequiredForLevel(p.Level),
            ProgressionRules.XpRequiredForLevel(Math.Min(p.Level + 1, ProgressionRules.MaxLevel)),
            p.Coins, p.TotalStars, p.StreakDays, p.IsDailyChestAvailable(today),
            p.Achievements.Count, AchievementCatalog.Items.Count,
            p.PlaytimeMinutes(today), p.DailyLimitMinutes, p.IsPlaytimeExceeded(today),
            p.WorldCoinsCollected(today), ProgressionRules.MaxWorldCoinsPerDay,
            p.EquippedDtos(), zones,
            p.KeysEarned, WorldCatalog.KeysTotal,
            Math.Min(p.DailyQuestSubjectsPlayed(today).Count, ProgressionRules.DailyQuestSubjects),
            ProgressionRules.DailyQuestSubjects,
            p.IsDailyQuestDone(today),
            recommendation is null
                ? null
                : new RecommendationDto(recommendation.Zone.Code, recommendation.Zone.Name.Get(p.Language),
                    recommendation.StationIndex, recommendation.Zone.Subject.ToContract()),
            p.Accessibility.ToDto(),
            assignments,
            p.DueReviews(today).Count);
    }

    public static AchievementDto ToDto(this AchievementDefinition a, GameLanguage lang, UnlockedAchievement? unlocked) => new(
        a.Code, a.Name.Get(lang), a.Description.Get(lang), a.Emoji, a.RewardCoins, unlocked is not null, unlocked?.UnlockedAtUtc);

    public static IReadOnlyList<AchievementDto> ToDtos(this IEnumerable<AchievementDefinition> items, Player p) =>
        items.Select(a => a.ToDto(p.Language, p.Achievements.FirstOrDefault(u => u.Code == a.Code))).ToList();

    public static ShopItemDto ToShopItem(this AccessoryDefinition item, Player p) => new(
        item.Code, item.Name.Get(p.Language), item.Emoji, item.Slot.ToContract(), item.Rarity.ToContract(),
        item.Price, item.RequiredLevel,
        IsOwned: p.Owns(item.Code),
        IsEquipped: p.EquippedIn(item.Slot) == item.Code,
        CanAfford: p.Coins >= item.Price,
        IsLevelLocked: p.Level < item.RequiredLevel);

    public static string SkillName(string code, GameLanguage lang) =>
        SkillCatalog.Find(code)?.Name.Get(lang) ?? code;

    public static QuestionDto ToDto(this ChallengeQuestion q, GameLanguage lang) =>
        new(q.Index, q.Subject.ToContract(), q.Prompt, q.Visual, q.Options, q.IsReview,
            string.IsNullOrEmpty(q.SkillCode) ? null : SkillName(q.SkillCode, lang));

    public static string MasteryStatus(int mastery) => mastery switch
    {
        >= MasteryRules.MasteredThreshold => "mastered",
        < MasteryRules.StrugglingThreshold => "struggling",
        _ => "progress"
    };

    /// <summary>Practised skills, weakest first (what to work on).</summary>
    public static IReadOnlyList<SkillStatDto> SkillStats(this Player p) =>
        p.Masteries
            .Select(m =>
            {
                var skill = SkillCatalog.Find(m.SkillCode);
                var mastery = p.MasteryPercent(m.SkillCode) ?? 0;
                return new SkillStatDto(m.SkillCode, skill?.Name.Get(p.Language) ?? m.SkillCode, skill?.Emoji ?? "📘",
                    m.Subject.ToContract(), mastery, m.Attempts,
                    m.Attempts == 0 ? 0 : (int)Math.Round(100.0 * m.Correct / m.Attempts), MasteryStatus(mastery));
            })
            .OrderBy(s => s.Mastery)
            .ToList();

    public static IReadOnlyList<ReviewItemDto> ReviewQueue(this Player p) =>
        p.Reviews.OrderBy(r => r.DueDate).Select(r =>
        {
            var skill = SkillCatalog.Find(r.SkillCode);
            return new ReviewItemDto(r.SkillCode, skill?.Name.Get(p.Language) ?? r.SkillCode, skill?.Emoji ?? "📘", (int)r.Box, r.DueDate);
        }).ToList();

    public static CustomQuestionDto ToDto(this CustomQuestion q) => new(
        q.Id, q.Subject.ToContract(), q.SkillCode, q.Language.ToContract(), q.MinDifficulty, q.MaxDifficulty,
        q.Prompt, q.Visual, q.CorrectAnswer, q.Distractors, q.Explanation, q.IsActive, q.UpdatedAtUtc);
}
