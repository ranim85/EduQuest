using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Entities;

// Owned entities of the Player aggregate. They have no identity outside their owner
// and are only modified through Player methods.

public sealed class StationProgress
{
    private StationProgress() { } // EF Core

    internal StationProgress(string zoneCode, int stationIndex)
    {
        ZoneCode = zoneCode;
        StationIndex = stationIndex;
    }

    public string ZoneCode { get; private set; } = string.Empty;
    public int StationIndex { get; private set; }
    public int BestStars { get; private set; }
    public int Completions { get; private set; }
    public DateTime LastPlayedUtc { get; private set; }

    internal void Record(int stars, DateTime nowUtc)
    {
        BestStars = Math.Max(BestStars, stars);
        Completions++;
        LastPlayedUtc = nowUtc;
    }
}

public sealed class OwnedAccessory
{
    private OwnedAccessory() { } // EF Core

    internal OwnedAccessory(string code, DateTime nowUtc)
    {
        Code = code;
        AcquiredAtUtc = nowUtc;
    }

    public string Code { get; private set; } = string.Empty;
    public DateTime AcquiredAtUtc { get; private set; }
}

public sealed class EquippedItem
{
    private EquippedItem() { } // EF Core

    internal EquippedItem(AccessorySlot slot, string code)
    {
        Slot = slot;
        Code = code;
    }

    public AccessorySlot Slot { get; private set; }
    public string Code { get; private set; } = string.Empty;

    internal void Replace(string code) => Code = code;
}

/// <summary>
/// Adaptive difficulty per subject: the offset goes up after two excellent sessions in a row
/// and down immediately after a struggling session, so the child stays in the "flow" zone.
/// </summary>
public sealed class SkillLevel
{
    public const int MinOffset = -3;
    public const int MaxOffset = 3;

    private SkillLevel() { } // EF Core

    internal SkillLevel(Subject subject) => Subject = subject;

    public Subject Subject { get; private set; }
    public int Offset { get; private set; }
    public int ConsecutiveExcellent { get; private set; }

    internal void Register(double accuracy)
    {
        if (accuracy >= 0.9)
        {
            ConsecutiveExcellent++;
            if (ConsecutiveExcellent >= 2)
            {
                Offset = Math.Min(MaxOffset, Offset + 1);
                ConsecutiveExcellent = 0;
            }
        }
        else if (accuracy < 0.5)
        {
            Offset = Math.Max(MinOffset, Offset - 1);
            ConsecutiveExcellent = 0;
        }
        else
        {
            ConsecutiveExcellent = 0;
        }
    }
}

public sealed class UnlockedAchievement
{
    private UnlockedAchievement() { } // EF Core

    internal UnlockedAchievement(string code, DateTime nowUtc)
    {
        Code = code;
        UnlockedAtUtc = nowUtc;
    }

    public string Code { get; private set; } = string.Empty;
    public DateTime UnlockedAtUtc { get; private set; }
}

/// <summary>Elo rating of one child on one skill (see <see cref="Rules.MasteryRules"/>).</summary>
public sealed class SkillMastery
{
    private SkillMastery() { } // EF Core

    internal SkillMastery(string skillCode, Subject subject, int initialRating)
    {
        SkillCode = skillCode;
        Subject = subject;
        Rating = initialRating;
    }

    public string SkillCode { get; private set; } = string.Empty;
    public Subject Subject { get; private set; }
    public int Rating { get; private set; } = Rules.MasteryRules.InitialRating;
    public int Attempts { get; private set; }
    public int Correct { get; private set; }
    public DateTime LastPracticedUtc { get; private set; }

    internal void Record(int difficulty, bool correct, DateTime nowUtc)
    {
        Rating = Rules.MasteryRules.Update(Rating, difficulty, correct, Attempts);
        Attempts++;
        if (correct) Correct++;
        LastPracticedUtc = nowUtc;
    }
}

/// <summary>
/// A skill the child got wrong, scheduled for spaced review (Leitner system): a mistake goes back to box 1
/// (tomorrow), each successful review moves it up a box (3, 7, 14, 30 days) until it graduates.
/// </summary>
public sealed class ReviewItem
{
    private ReviewItem() { } // EF Core

    internal ReviewItem(string skillCode, Subject subject, int difficulty, DateOnly today)
    {
        SkillCode = skillCode;
        Subject = subject;
        Reset(difficulty, today);
    }

    public string SkillCode { get; private set; } = string.Empty;
    public Subject Subject { get; private set; }
    public int Difficulty { get; private set; }
    public ReviewBox Box { get; private set; } = ReviewBox.Box1;
    public DateOnly DueDate { get; private set; }

    public bool IsDue(DateOnly today) => DueDate <= today;

    internal void Reset(int difficulty, DateOnly today)
    {
        Difficulty = Math.Clamp(difficulty, 1, 10);
        Box = ReviewBox.Box1;
        DueDate = today.AddDays(Rules.MasteryRules.IntervalDays(ReviewBox.Box1));
    }

    /// <summary>Moves the item up one box. Returns true when it graduates (leaves the review queue).</summary>
    internal bool Promote(DateOnly today)
    {
        if (Box == ReviewBox.Box5) return true;
        Box++;
        DueDate = today.AddDays(Rules.MasteryRules.IntervalDays(Box));
        return false;
    }
}

/// <summary>Per-child accessibility preferences, set by the parent or teacher.</summary>
public sealed class AccessibilityOptions
{
    public bool DyslexiaFriendlyFont { get; private set; }
    public bool HighContrast { get; private set; }
    public bool ReduceMotion { get; private set; }
    public bool LargeText { get; private set; }

    internal void Update(bool dyslexiaFriendlyFont, bool highContrast, bool reduceMotion, bool largeText)
    {
        DyslexiaFriendlyFont = dyslexiaFriendlyFont;
        HighContrast = highContrast;
        ReduceMotion = reduceMotion;
        LargeText = largeText;
    }
}
