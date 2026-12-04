using EduQuest.Domain.Common;
using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Catalog;

public sealed record ZoneDefinition(
    string Code,
    Subject Subject,
    int RequiredLevel,
    int StationCount,
    string Emoji,
    LocalizedText Name,
    LocalizedText Description,
    int RequiredKeys = 0)
{
    /// <summary>Later stations of a zone are harder: +0, +0, +1, +1, +2 (the last one is the zone "boss").</summary>
    public int StationDifficultyBonus(int stationIndex) => stationIndex / 2;
}

/// <summary>
/// The island: four themed zones open from the start (the child chooses and alternates subjects freely),
/// plus the Champions' Castle, opened by the four crystal keys earned in each subject zone.
/// Static reference data lives in code so it is versioned, reviewed and unit tested like the rest of the rules.
/// </summary>
public static class WorldCatalog
{
    public static readonly IReadOnlyList<ZoneDefinition> Zones =
    [
        new("beach", Subject.Math, 1, 5, "🏖️",
            new("Plage des Nombres", "Number Beach", "شاطئ الأرقام"),
            new("Compte les coquillages et résous les calculs des crabes.", "Count shells and solve the crabs' sums.", "عُدّ الأصداف وحُلّ تمارين السرطانات الحسابية.")),
        new("forest", Subject.Language, 1, 5, "🌳",
            new("Forêt des Mots", "Word Forest", "غابة الكلمات"),
            new("Les arbres parlants te font lire et écrire.", "Talking trees help you read and spell.", "الأشجار المتكلمة تساعدك على القراءة والكتابة.")),
        new("caves", Subject.Logic, 1, 5, "💎",
            new("Grottes de Cristal", "Crystal Caves", "كهوف الكريستال"),
            new("Suites, formes et énigmes dans les cristaux.", "Sequences, patterns and riddles in the crystals.", "متتاليات وأنماط وألغاز داخل البلّورات.")),
        new("volcano", Subject.Science, 1, 5, "🌋",
            new("Volcan des Découvertes", "Discovery Volcano", "بركان الاكتشافات"),
            new("Animaux, planètes et corps humain.", "Animals, planets and the human body.", "الحيوانات والكواكب وجسم الإنسان.")),
        new("castle", Subject.Mixed, 1, 5, "🏰",
            new("Château des Champions", "Champions' Castle", "قلعة الأبطال"),
            new("Le grand défi final mélange toutes les matières !", "The final challenge mixes every subject!", "التحدّي الأخير يجمع كل المواد!"),
            RequiredKeys: 4)
    ];

    /// <summary>A subject zone grants its crystal key once its third station has at least one star.</summary>
    public const int KeyStationIndex = 2;

    public static int KeysTotal => Zones.Count(z => z.Subject != Subject.Mixed);

    public static ZoneDefinition? Find(string code) =>
        Zones.FirstOrDefault(z => string.Equals(z.Code, code, StringComparison.OrdinalIgnoreCase));

    public static int TotalStations => Zones.Sum(z => z.StationCount);
}
