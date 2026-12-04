using EduQuest.Domain.Enums;

namespace EduQuest.Application.Challenges.Content;

public sealed record WordEntry(string Emoji, string Fr, string En, string Ar);

/// <summary>Picture-word pairs for reading and spelling activities (French, English, Arabic).</summary>
public static class WordBank
{
    public static readonly IReadOnlyList<WordEntry> Words =
    [
        new("🐶", "chien", "dog", "كلب"),
        new("🐱", "chat", "cat", "قطة"),
        new("🍎", "pomme", "apple", "تفاحة"),
        new("☀️", "soleil", "sun", "شمس"),
        new("🐟", "poisson", "fish", "سمكة"),
        new("🏠", "maison", "house", "بيت"),
        new("🌳", "arbre", "tree", "شجرة"),
        new("🚗", "voiture", "car", "سيارة"),
        new("📖", "livre", "book", "كتاب"),
        new("⭐", "étoile", "star", "نجمة"),
        new("🌙", "lune", "moon", "قمر"),
        new("🦁", "lion", "lion", "أسد"),
        new("🐘", "éléphant", "elephant", "فيل"),
        new("🍌", "banane", "banana", "موزة"),
        new("🎈", "ballon", "balloon", "بالون"),
        new("🐢", "tortue", "turtle", "سلحفاة"),
        new("🌸", "fleur", "flower", "زهرة"),
        new("🐦", "oiseau", "bird", "عصفور"),
        new("🦋", "papillon", "butterfly", "فراشة"),
        new("🍓", "fraise", "strawberry", "فراولة"),
        new("🚲", "vélo", "bike", "دراجة"),
        new("✈️", "avion", "plane", "طائرة"),
        new("🎂", "gâteau", "cake", "كعكة"),
        new("🐰", "lapin", "rabbit", "أرنب"),
        new("🦒", "girafe", "giraffe", "زرافة"),
        new("🥕", "carotte", "carrot", "جزرة"),
        new("🐸", "grenouille", "frog", "ضفدع"),
        new("🐝", "abeille", "bee", "نحلة"),
        new("🚀", "fusée", "rocket", "صاروخ"),
        new("🦊", "renard", "fox", "ثعلب"),
        new("🐻", "ours", "bear", "دب"),
        new("🍇", "raisin", "grapes", "عنب"),
        new("👑", "couronne", "crown", "تاج"),
        new("🐴", "cheval", "horse", "حصان"),
        new("🐭", "souris", "mouse", "فأر"),
        new("🧀", "fromage", "cheese", "جبن"),
        new("🐙", "pieuvre", "octopus", "أخطبوط"),
        new("🦀", "crabe", "crab", "سلطعون"),
        new("🏝️", "île", "island", "جزيرة"),
        new("🌋", "volcan", "volcano", "بركان"),
        new("🏰", "château", "castle", "قلعة"),
        new("🐧", "pingouin", "penguin", "بطريق")
    ];

    public static string WordFor(WordEntry entry, GameLanguage lang) => lang switch
    {
        GameLanguage.English => entry.En,
        GameLanguage.Arabic => entry.Ar,
        _ => entry.Fr
    };
}
