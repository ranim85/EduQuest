namespace EduQuest.Domain.Rules;

/// <summary>Experience curve, reward formulas and daily limits. Centralised so they are easy to balance and test.</summary>
public static class ProgressionRules
{
    public const int MaxLevel = 50;
    public const int StarsPerStation = 3;
    public const int MaxWorldCoinsPerDay = 15;
    public const int WorldCoinValue = 2;
    public const int MaxPlaytimeSecondsPerHeartbeat = 120;
    public static readonly TimeSpan ChallengeLifetime = TimeSpan.FromHours(2);
    /// <summary>"Island tour" daily quest: play this many different subjects in one day.</summary>
    public const int DailyQuestSubjects = 3;
    public const int DailyQuestReward = 30;

    /// <summary>Total XP needed to reach <paramref name="level"/>: L2 = 100, L3 = 300, L4 = 600, L5 = 1000…</summary>
    public static int XpRequiredForLevel(int level) =>
        level <= 1 ? 0 : 50 * level * (level - 1);

    public static int LevelForXp(int xp)
    {
        var level = 1;
        while (level < MaxLevel && xp >= XpRequiredForLevel(level + 1))
        {
            level++;
        }
        return level;
    }

    public static int StarsFor(int correct, int total)
    {
        if (total <= 0) return 0;
        var ratio = (double)correct / total;
        return ratio switch
        {
            >= 1.0 => 3,
            >= 0.8 => 2,
            >= 0.5 => 1,
            _ => 0
        };
    }

    public static int CoinsFor(int correct, int stars, bool alreadyMastered)
    {
        var coins = correct * 3 + stars * 3;
        if (alreadyMastered) return coins / 2;              // replay reward, anti-farming
        if (stars == StarsPerStation) coins += 10;          // first perfect run bonus
        return coins;
    }

    public static int XpFor(int correct, int difficulty, bool alreadyMastered)
    {
        var xp = correct * 10 + difficulty * 2;
        return alreadyMastered ? xp / 2 : xp;
    }

    public static int LevelUpBonus(int newLevel) => 25 * newLevel;

    /// <summary>Daily chest grows with the streak, capped at 7 days.</summary>
    public static int DailyChestReward(int streakDays) => 20 + Math.Min(streakDays, 7) * 10;
}
