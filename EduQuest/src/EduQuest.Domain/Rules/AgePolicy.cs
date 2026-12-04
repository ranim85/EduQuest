using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Rules;

/// <summary>
/// Maps a child's age to a starting difficulty on a 1..10 scale.
/// Main target is 6-10 years, but the scale is extended to 4-12 to cover younger and older players.
/// </summary>
public static class AgePolicy
{
    public const int MinAge = 4;
    public const int MaxAge = 12;
    public const int MinDifficulty = 1;
    public const int MaxDifficulty = 10;

    public static bool IsValidAge(int age) => age is >= MinAge and <= MaxAge;

    /// <summary>4 → 1, 6 → 3, 8 → 5, 10 → 7, 12 → 9.</summary>
    public static int BaseDifficultyForAge(int age) =>
        Math.Clamp(age - 3, MinDifficulty, MaxDifficulty);

    public static AgeBand BandFor(int age) => age switch
    {
        <= 5 => AgeBand.Explorer,
        <= 7 => AgeBand.Adventurer,
        <= 10 => AgeBand.Champion,
        _ => AgeBand.Master
    };

    public static string BandLabel(AgeBand band, GameLanguage language) => (band, language) switch
    {
        (AgeBand.Explorer, GameLanguage.English) => "Little Explorers (4-5)",
        (AgeBand.Adventurer, GameLanguage.English) => "Adventurers (6-7)",
        (AgeBand.Champion, GameLanguage.English) => "Champions (8-10)",
        (AgeBand.Master, GameLanguage.English) => "Masters (11-12)",
        (AgeBand.Explorer, GameLanguage.Arabic) => "المستكشفون الصغار (4-5 سنوات)",
        (AgeBand.Adventurer, GameLanguage.Arabic) => "المغامرون (6-7 سنوات)",
        (AgeBand.Champion, GameLanguage.Arabic) => "الأبطال (8-10 سنوات)",
        (AgeBand.Master, GameLanguage.Arabic) => "الأساتذة (11-12 سنة)",
        (AgeBand.Explorer, _) => "Petits explorateurs (4-5 ans)",
        (AgeBand.Adventurer, _) => "Aventuriers (6-7 ans)",
        (AgeBand.Champion, _) => "Champions (8-10 ans)",
        _ => "Maîtres (11-12 ans)"
    };

    /// <summary>Young players get fewer questions per challenge to match their attention span.</summary>
    public static int QuestionsPerChallenge(int difficulty) => difficulty <= 2 ? 4 : 5;

    /// <summary>Questions are read aloud automatically for pre-readers.</summary>
    public static bool ShouldReadAloud(int difficulty) => difficulty <= 3;
}
