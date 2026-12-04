using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Rules;

/// <summary>
/// Knowledge tracing with an Elo model: every question has a rating derived from its difficulty,
/// every (child, skill) pair has a rating. After each answer the skill rating moves towards the outcome,
/// by more when the result was unexpected. It is the model chess and many adaptive-learning systems use.
/// </summary>
public static class MasteryRules
{
    public const int InitialRating = 1000;
    public const int MinRating = 400;
    public const int MaxRating = 2400;
    private const double Scale = 400.0;

    /// <summary>Difficulty 1 → 800 … difficulty 10 → 1700.</summary>
    public static int ItemRating(int difficulty) => 700 + 100 * Math.Clamp(difficulty, 1, 10);

    /// <summary>Probability that a child with <paramref name="skillRating"/> answers an item of this difficulty.</summary>
    public static double ExpectedSuccess(int skillRating, int difficulty) =>
        1.0 / (1.0 + Math.Pow(10, (ItemRating(difficulty) - skillRating) / Scale));

    /// <summary>Learns fast on the first answers, then stabilises.</summary>
    public static int KFactor(int attempts) => attempts < 10 ? 64 : 32;

    public static int Update(int skillRating, int difficulty, bool correct, int attempts)
    {
        var expected = ExpectedSuccess(skillRating, difficulty);
        var delta = KFactor(attempts) * ((correct ? 1.0 : 0.0) - expected);
        return Math.Clamp((int)Math.Round(skillRating + delta), MinRating, MaxRating);
    }

    /// <summary>0–100: chance of success at the level the child currently plays.</summary>
    public static int MasteryPercent(int skillRating, int currentDifficulty) =>
        (int)Math.Round(100 * ExpectedSuccess(skillRating, currentDifficulty));

    public const int MasteredThreshold = 80;
    public const int StrugglingThreshold = 50;

    // ------------------------------------------------------------------ spaced repetition (Leitner)

    /// <summary>Days until the next review for each Leitner box.</summary>
    public static int IntervalDays(ReviewBox box) => box switch
    {
        ReviewBox.Box1 => 1,
        ReviewBox.Box2 => 3,
        ReviewBox.Box3 => 7,
        ReviewBox.Box4 => 14,
        _ => 30
    };

    public const int MaxReviewItems = 40;
}
