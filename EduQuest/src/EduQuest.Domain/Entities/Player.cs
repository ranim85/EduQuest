using System.Text.RegularExpressions;
using EduQuest.Domain.Catalog;
using EduQuest.Domain.Common;
using EduQuest.Domain.Enums;
using EduQuest.Domain.Rules;

namespace EduQuest.Domain.Entities;

/// <summary>Result of a finished challenge, returned to the application layer to build the reward screen.</summary>
public sealed record SessionOutcome(
    int Correct,
    int Total,
    int Stars,
    int CoinsEarned,
    int BonusCoins,
    int XpEarned,
    int PreviousLevel,
    int NewLevel,
    IReadOnlyList<AchievementDefinition> NewAchievements,
    IReadOnlyList<ZoneDefinition> NewlyUnlockedZones,
    int NextDifficulty,
    bool DailyQuestCompleted = false,
    bool KeyEarned = false)
{
    public bool LeveledUp => NewLevel > PreviousLevel;
}

/// <summary>Where the guide beam points: the station that best balances the child's practice.</summary>
public sealed record StationRecommendation(ZoneDefinition Zone, int StationIndex);

public sealed record DailyChestOutcome(int Coins, int StreakDays, IReadOnlyList<AchievementDefinition> NewAchievements);

/// <summary>
/// Aggregate root representing a child profile: progression, wallet, inventory, adaptive skills and parental settings.
/// All invariants (enough coins, level requirements, daily limits…) are enforced here.
/// </summary>
public sealed partial class Player : Entity
{
    private readonly List<StationProgress> _stations = [];
    private readonly List<OwnedAccessory> _ownedAccessories = [];
    private readonly List<EquippedItem> _equippedItems = [];
    private readonly List<SkillLevel> _skills = [];
    private readonly List<UnlockedAchievement> _achievements = [];
    private readonly List<SkillMastery> _masteries = [];
    private readonly List<ReviewItem> _reviews = [];

    private Player() { } // EF Core

    public Guid OwnerAccountId { get; private set; }
    /// <summary>Set when the profile is a student of a teacher's classroom.</summary>
    public Guid? ClassroomId { get; private set; }
    public AccessibilityOptions Accessibility { get; private set; } = new();
    public int ReviewsPassed { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public int Age { get; private set; }
    public GameLanguage Language { get; private set; }
    public DifficultyPreference DifficultyPreference { get; private set; }
    /// <summary>0 means unlimited.</summary>
    public int DailyLimitMinutes { get; private set; }
    public string AvatarColor { get; private set; } = "#FFB347";
    public DateTime CreatedAtUtc { get; private set; }

    public int Xp { get; private set; }
    public int Level { get; private set; } = 1;
    public int Coins { get; private set; }
    public int LifetimeCoins { get; private set; }
    public int SessionsCompleted { get; private set; }
    public int PerfectSessions { get; private set; }
    public int CorrectAnswers { get; private set; }
    public int TotalAnswers { get; private set; }

    public int StreakDays { get; private set; }
    public DateOnly? LastChestClaimDate { get; private set; }

    public DateOnly? PlaytimeDate { get; private set; }
    public int PlaytimeSecondsToday { get; private set; }

    public DateOnly? DailyQuestDate { get; private set; }
    /// <summary>Comma-separated subjects played on <see cref="DailyQuestDate"/>.</summary>
    public string DailyQuestSubjects { get; private set; } = string.Empty;
    public int DailyQuestsCompleted { get; private set; }

    public DateOnly? WorldCoinsDate { get; private set; }
    public string WorldCoinKeysToday { get; private set; } = string.Empty;

    public IReadOnlyCollection<StationProgress> Stations => _stations.AsReadOnly();
    public IReadOnlyCollection<OwnedAccessory> OwnedAccessories => _ownedAccessories.AsReadOnly();
    public IReadOnlyCollection<EquippedItem> EquippedItems => _equippedItems.AsReadOnly();
    public IReadOnlyCollection<SkillLevel> Skills => _skills.AsReadOnly();
    public IReadOnlyCollection<UnlockedAchievement> Achievements => _achievements.AsReadOnly();
    public IReadOnlyCollection<SkillMastery> Masteries => _masteries.AsReadOnly();
    public IReadOnlyCollection<ReviewItem> Reviews => _reviews.AsReadOnly();

    public int TotalStars => _stations.Sum(s => s.BestStars);
    public AgeBand AgeBand => AgePolicy.BandFor(Age);

    /// <summary>Crystal keys: one per subject zone whose key station has at least one star.</summary>
    public int KeysEarned => WorldCatalog.Zones.Count(HasKeyOf);

    public bool HasKeyOf(ZoneDefinition zone) =>
        zone.Subject != Subject.Mixed && StarsFor(zone.Code, WorldCatalog.KeyStationIndex) >= 1;

    // ------------------------------------------------------------------ creation & settings

    public static Player Create(Guid ownerAccountId, string displayName, int age, GameLanguage language,
        string avatarColor, DateTime nowUtc)
    {
        var player = new Player
        {
            OwnerAccountId = ownerAccountId,
            CreatedAtUtc = nowUtc,
            Coins = 50,          // welcome gift so the shop is not empty-handed on day one
            LifetimeCoins = 50
        };
        player.UpdateSettings(displayName, age, language, DifficultyPreference.Normal, 0, avatarColor);
        return player;
    }

    public void UpdateSettings(string displayName, int age, GameLanguage language,
        DifficultyPreference preference, int dailyLimitMinutes, string avatarColor)
    {
        var name = (displayName ?? string.Empty).Trim();
        if (name.Length is < 2 or > 24)
            throw new DomainException(DomainErrors.InvalidName, "The name must contain 2 to 24 characters.");
        if (!AgePolicy.IsValidAge(age))
            throw new DomainException(DomainErrors.InvalidAge, $"Age must be between {AgePolicy.MinAge} and {AgePolicy.MaxAge}.");
        if (dailyLimitMinutes is < 0 or > 240)
            throw new DomainException(DomainErrors.InvalidLimit, "Daily limit must be between 0 (unlimited) and 240 minutes.");
        if (!ColorRegex().IsMatch(avatarColor ?? string.Empty))
            throw new DomainException(DomainErrors.InvalidColor, "Avatar colour must be a #RRGGBB value.");

        DisplayName = name;
        Age = age;
        Language = Enum.IsDefined(language) ? language : GameLanguage.French;
        DifficultyPreference = Enum.IsDefined(preference) ? preference : DifficultyPreference.Normal;
        DailyLimitMinutes = dailyLimitMinutes;
        AvatarColor = avatarColor!.ToUpperInvariant();
    }

    public void UpdateAccessibility(bool dyslexiaFriendlyFont, bool highContrast, bool reduceMotion, bool largeText) =>
        Accessibility.Update(dyslexiaFriendlyFont, highContrast, reduceMotion, largeText);

    public void AssignToClassroom(Guid? classroomId) => ClassroomId = classroomId;

    // ------------------------------------------------------------------ knowledge tracing & spaced repetition

    public SkillMastery? MasteryOf(string skillCode) => _masteries.FirstOrDefault(m => m.SkillCode == skillCode);

    /// <summary>Mastery 0–100 at the level the child currently plays; null when the skill was never practised.</summary>
    public int? MasteryPercent(string skillCode)
    {
        var mastery = MasteryOf(skillCode);
        return mastery is null ? null : MasteryRules.MasteryPercent(mastery.Rating, EffectiveDifficulty(mastery.Subject));
    }

    public IReadOnlyList<ReviewItem> DueReviews(DateOnly today) =>
        _reviews.Where(r => r.IsDue(today)).OrderBy(r => r.Box).ThenBy(r => r.DueDate).ToList();

    /// <summary>
    /// Learning signal for one answer: updates the skill's Elo rating and the Leitner review queue.
    /// Rewards (coins, stars) stay computed per challenge in <see cref="CompleteChallenge"/>.
    /// </summary>
    public void RecordAnswer(string skillCode, Subject subject, int difficulty, bool correct, bool isReview, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(skillCode)) return;
        var today = DateOnly.FromDateTime(nowUtc);

        var mastery = MasteryOf(skillCode);
        if (mastery is null)
        {
            mastery = new SkillMastery(skillCode, subject, MasteryRules.ItemRating(difficulty));
            _masteries.Add(mastery);
        }
        mastery.Record(difficulty, correct, nowUtc);

        var review = _reviews.FirstOrDefault(r => r.SkillCode == skillCode);
        if (!correct)
        {
            if (review is not null)
            {
                review.Reset(difficulty, today);
                return;
            }
            if (_reviews.Count >= MasteryRules.MaxReviewItems)
            {
                // Keep the queue bounded: drop the item closest to graduation.
                var oldest = _reviews.OrderByDescending(r => r.Box).ThenByDescending(r => r.DueDate).First();
                _reviews.Remove(oldest);
            }
            _reviews.Add(new ReviewItem(skillCode, subject, difficulty, today));
            return;
        }

        if (review is not null && (isReview || review.IsDue(today)))
        {
            if (isReview) ReviewsPassed++;
            if (review.Promote(today)) _reviews.Remove(review);
        }
    }

    // ------------------------------------------------------------------ world & difficulty

    public bool IsZoneUnlocked(ZoneDefinition zone) =>
        Level >= zone.RequiredLevel && KeysEarned >= zone.RequiredKeys;

    public int StarsFor(string zoneCode, int stationIndex) =>
        _stations.FirstOrDefault(s => s.ZoneCode == zoneCode && s.StationIndex == stationIndex)?.BestStars ?? 0;

    /// <summary>A station is open when its zone is unlocked and the previous station has at least one star.</summary>
    public bool IsStationUnlocked(ZoneDefinition zone, int stationIndex) =>
        IsZoneUnlocked(zone)
        && stationIndex >= 0 && stationIndex < zone.StationCount
        && (stationIndex == 0 || StarsFor(zone.Code, stationIndex - 1) >= 1);

    public bool IsZoneMastered(string zoneCode)
    {
        var zone = WorldCatalog.Find(zoneCode);
        if (zone is null) return false;
        for (var i = 0; i < zone.StationCount; i++)
        {
            if (StarsFor(zone.Code, i) < ProgressionRules.StarsPerStation) return false;
        }
        return true;
    }

    /// <summary>Age baseline + parent preference (±2) + adaptive offset, clamped to 1..10.</summary>
    public int EffectiveDifficulty(Subject subject)
    {
        var adaptive = subject == Subject.Mixed
            ? (_skills.Count == 0 ? 0 : (int)Math.Round(_skills.Average(s => s.Offset)))
            : _skills.FirstOrDefault(s => s.Subject == subject)?.Offset ?? 0;

        return Math.Clamp(
            AgePolicy.BaseDifficultyForAge(Age) + (int)DifficultyPreference * 2 + adaptive,
            AgePolicy.MinDifficulty,
            AgePolicy.MaxDifficulty);
    }

    public void EnsureCanPlay(ZoneDefinition zone, int stationIndex)
    {
        if (!IsZoneUnlocked(zone))
            throw new DomainException(DomainErrors.ZoneLocked,
                zone.RequiredKeys > 0
                    ? $"Zone '{zone.Code}' requires {zone.RequiredKeys} crystal keys ({KeysEarned} earned)."
                    : $"Zone '{zone.Code}' requires level {zone.RequiredLevel}.");
        if (!IsStationUnlocked(zone, stationIndex))
            throw new DomainException(DomainErrors.StationLocked, "Finish the previous station first.");
    }

    // ------------------------------------------------------------------ challenge results

    public SessionOutcome CompleteChallenge(ZoneDefinition zone, int stationIndex, Subject subject,
        int correct, int total, int difficulty, DateTime nowUtc)
    {
        EnsureCanPlay(zone, stationIndex);
        correct = Math.Clamp(correct, 0, Math.Max(total, 0));

        var unlockedBefore = WorldCatalog.Zones.Where(IsZoneUnlocked).Select(z => z.Code).ToHashSet();
        var hadKey = HasKeyOf(zone);
        var previousLevel = Level;

        var progress = _stations.FirstOrDefault(s => s.ZoneCode == zone.Code && s.StationIndex == stationIndex);
        if (progress is null)
        {
            progress = new StationProgress(zone.Code, stationIndex);
            _stations.Add(progress);
        }

        var alreadyMastered = progress.BestStars >= ProgressionRules.StarsPerStation;
        var stars = ProgressionRules.StarsFor(correct, total);
        var coins = ProgressionRules.CoinsFor(correct, stars, alreadyMastered);
        var xp = ProgressionRules.XpFor(correct, difficulty, alreadyMastered);

        progress.Record(stars, nowUtc);
        SessionsCompleted++;
        CorrectAnswers += correct;
        TotalAnswers += total;
        if (total > 0 && correct == total) PerfectSessions++;

        var accuracy = total == 0 ? 0 : (double)correct / total;
        if (subject != Subject.Mixed) GetOrCreateSkill(subject).Register(accuracy);

        Earn(coins);
        var questCompleted = RegisterDailyQuest(DateOnly.FromDateTime(nowUtc), zone.Subject);
        var bonus = questCompleted ? ProgressionRules.DailyQuestReward : 0;
        if (questCompleted) Earn(ProgressionRules.DailyQuestReward);
        bonus += AddXp(xp);
        var achievements = UnlockAchievements(nowUtc, out var achievementCoins);
        bonus += achievementCoins;

        var newlyUnlocked = WorldCatalog.Zones
            .Where(z => IsZoneUnlocked(z) && !unlockedBefore.Contains(z.Code))
            .ToList();

        return new SessionOutcome(correct, total, stars, coins, bonus, xp, previousLevel, Level,
            achievements, newlyUnlocked, EffectiveDifficulty(subject), questCompleted, !hadKey && HasKeyOf(zone));
    }

    // ------------------------------------------------------------------ balanced practice (interleaving)

    public IReadOnlyList<string> DailyQuestSubjectsPlayed(DateOnly today) =>
        DailyQuestDate == today && DailyQuestSubjects.Length > 0
            ? DailyQuestSubjects.Split(',', StringSplitOptions.RemoveEmptyEntries)
            : [];

    public bool IsDailyQuestDone(DateOnly today) =>
        DailyQuestSubjectsPlayed(today).Count >= ProgressionRules.DailyQuestSubjects;

    /// <summary>Records the subject played today; returns true the moment the island tour is completed.</summary>
    private bool RegisterDailyQuest(DateOnly today, Subject subject)
    {
        var played = DailyQuestSubjectsPlayed(today).ToList();
        if (played.Contains(subject.ToString())) return false;

        var wasDone = played.Count >= ProgressionRules.DailyQuestSubjects;
        played.Add(subject.ToString());
        DailyQuestDate = today;
        DailyQuestSubjects = string.Join(',', played);

        if (wasDone || played.Count < ProgressionRules.DailyQuestSubjects) return false;
        DailyQuestsCompleted++;
        return true;
    }

    /// <summary>
    /// Picks the next station to suggest. Subjects not yet played today come first (daily interleaving),
    /// then the least advanced zone, so the child naturally alternates instead of finishing one subject at a time.
    /// </summary>
    public StationRecommendation? RecommendNext(DateOnly today, IReadOnlyCollection<Subject>? prioritySubjects = null)
    {
        var playedToday = DailyQuestSubjectsPlayed(today);
        var candidates = new List<(ZoneDefinition Zone, int Station, int Priority)>();

        for (var order = 0; order < WorldCatalog.Zones.Count; order++)
        {
            var zone = WorldCatalog.Zones[order];
            if (!IsZoneUnlocked(zone)) continue;

            var station = Enumerable.Range(0, zone.StationCount)
                .Where(i => IsStationUnlocked(zone, i))
                .Select(i => (Index: i, Stars: StarsFor(zone.Code, i)))
                .Where(s => s.Stars < ProgressionRules.StarsPerStation)
                .OrderBy(s => s.Stars == 0 ? 0 : 1).ThenBy(s => s.Index)
                .Select(s => (int?)s.Index)
                .FirstOrDefault();
            if (station is null) continue;

            var zoneStars = Enumerable.Range(0, zone.StationCount).Sum(i => StarsFor(zone.Code, i));
            var notPlayedToday = !playedToday.Contains(zone.Subject.ToString());
            // Lower is better: homework subjects first, then not played today, then fewer stars, then catalog order.
            var assigned = prioritySubjects is not null && prioritySubjects.Contains(zone.Subject);
            var priority = (assigned ? 0 : 10_000) + (notPlayedToday ? 0 : 1000) + zoneStars * 10 + order;
            candidates.Add((zone, station.Value, priority));
        }

        var best = candidates.OrderBy(c => c.Priority).FirstOrDefault();
        return best.Zone is null ? null : new StationRecommendation(best.Zone, best.Station);
    }

    /// <summary>Adds XP, handles level-ups and returns the level-up coin bonus.</summary>
    private int AddXp(int amount)
    {
        if (amount <= 0) return 0;
        var before = Level;
        Xp += amount;
        Level = ProgressionRules.LevelForXp(Xp);

        var bonus = 0;
        for (var lvl = before + 1; lvl <= Level; lvl++) bonus += ProgressionRules.LevelUpBonus(lvl);
        Earn(bonus);
        return bonus;
    }

    private SkillLevel GetOrCreateSkill(Subject subject)
    {
        var skill = _skills.FirstOrDefault(s => s.Subject == subject);
        if (skill is null)
        {
            skill = new SkillLevel(subject);
            _skills.Add(skill);
        }
        return skill;
    }

    // ------------------------------------------------------------------ wallet & shop

    private void Earn(int amount)
    {
        if (amount <= 0) return;
        Coins += amount;
        LifetimeCoins += amount;
    }

    public bool Owns(string accessoryCode) =>
        _ownedAccessories.Any(o => string.Equals(o.Code, accessoryCode, StringComparison.OrdinalIgnoreCase));

    public string? EquippedIn(AccessorySlot slot) => _equippedItems.FirstOrDefault(e => e.Slot == slot)?.Code;

    public IReadOnlyList<AchievementDefinition> Purchase(AccessoryDefinition item, DateTime nowUtc)
    {
        if (Owns(item.Code))
            throw new DomainException(DomainErrors.AlreadyOwned, "You already own this item.");
        if (Level < item.RequiredLevel)
            throw new DomainException(DomainErrors.LevelTooLow, $"Requires level {item.RequiredLevel}.");
        if (Coins < item.Price)
            throw new DomainException(DomainErrors.NotEnoughCoins, "Not enough coins.");

        Coins -= item.Price;
        _ownedAccessories.Add(new OwnedAccessory(item.Code, nowUtc));
        Equip(item);
        return UnlockAchievements(nowUtc, out _);
    }

    public void Equip(AccessoryDefinition item)
    {
        if (!Owns(item.Code))
            throw new DomainException(DomainErrors.NotOwned, "Buy this item before equipping it.");

        var current = _equippedItems.FirstOrDefault(e => e.Slot == item.Slot);
        if (current is null) _equippedItems.Add(new EquippedItem(item.Slot, item.Code));
        else current.Replace(item.Code);
    }

    public void Unequip(AccessorySlot slot) => _equippedItems.RemoveAll(e => e.Slot == slot);

    // ------------------------------------------------------------------ daily engagement

    public bool IsDailyChestAvailable(DateOnly today) => LastChestClaimDate != today;

    public DailyChestOutcome ClaimDailyChest(DateOnly today, DateTime nowUtc)
    {
        if (!IsDailyChestAvailable(today))
            throw new DomainException(DomainErrors.ChestAlreadyClaimed, "Come back tomorrow for a new chest!");

        StreakDays = LastChestClaimDate == today.AddDays(-1) ? StreakDays + 1 : 1;
        LastChestClaimDate = today;

        var reward = ProgressionRules.DailyChestReward(StreakDays);
        Earn(reward);
        var achievements = UnlockAchievements(nowUtc, out var extra);
        return new DailyChestOutcome(reward + extra, StreakDays, achievements);
    }

    public IReadOnlyList<string> WorldCoinsCollected(DateOnly today) =>
        WorldCoinsDate == today && WorldCoinKeysToday.Length > 0
            ? WorldCoinKeysToday.Split(',', StringSplitOptions.RemoveEmptyEntries)
            : [];

    /// <summary>Coins hidden on the island: server-side capped per day so the economy cannot be farmed.</summary>
    public int CollectWorldCoin(DateOnly today, string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 8 || key.Contains(',')) return 0;
        if (WorldCoinsDate != today)
        {
            WorldCoinsDate = today;
            WorldCoinKeysToday = string.Empty;
        }

        var collected = WorldCoinsCollected(today);
        if (collected.Count >= ProgressionRules.MaxWorldCoinsPerDay || collected.Contains(key)) return 0;

        WorldCoinKeysToday = collected.Count == 0 ? key : $"{WorldCoinKeysToday},{key}";
        Earn(ProgressionRules.WorldCoinValue);
        return ProgressionRules.WorldCoinValue;
    }

    // ------------------------------------------------------------------ parental screen-time control

    public int PlaytimeMinutes(DateOnly today) => PlaytimeDate == today ? PlaytimeSecondsToday / 60 : 0;

    public bool IsPlaytimeExceeded(DateOnly today) =>
        DailyLimitMinutes > 0 && PlaytimeMinutes(today) >= DailyLimitMinutes;

    public void AddPlaytime(DateOnly today, int seconds)
    {
        seconds = Math.Clamp(seconds, 0, ProgressionRules.MaxPlaytimeSecondsPerHeartbeat);
        if (PlaytimeDate != today)
        {
            PlaytimeDate = today;
            PlaytimeSecondsToday = 0;
        }
        PlaytimeSecondsToday += seconds;
    }

    // ------------------------------------------------------------------ achievements

    public bool HasAchievement(string code) => _achievements.Any(a => a.Code == code);

    private List<AchievementDefinition> UnlockAchievements(DateTime nowUtc, out int rewardCoins)
    {
        rewardCoins = 0;
        var unlocked = new List<AchievementDefinition>();
        bool changed;
        do // rewards can themselves satisfy another condition (e.g. lifetime coins)
        {
            changed = false;
            foreach (var definition in AchievementCatalog.Items)
            {
                if (HasAchievement(definition.Code) || !definition.IsSatisfiedBy(this)) continue;
                _achievements.Add(new UnlockedAchievement(definition.Code, nowUtc));
                Earn(definition.RewardCoins);
                rewardCoins += definition.RewardCoins;
                unlocked.Add(definition);
                changed = true;
            }
        } while (changed);
        return unlocked;
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColorRegex();
}
