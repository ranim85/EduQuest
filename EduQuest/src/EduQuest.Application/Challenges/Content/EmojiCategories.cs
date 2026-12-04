namespace EduQuest.Application.Challenges.Content;

public sealed record EmojiCategory(string Fr, string En, string Ar, IReadOnlyList<string> Items);

/// <summary>Groups used by "odd one out" and pattern puzzles.</summary>
public static class EmojiCategories
{
    public static readonly IReadOnlyList<EmojiCategory> All =
    [
        new("des animaux", "animals", "حيوانات", ["🐶", "🐱", "🐰", "🦊", "🐻", "🐸", "🐼", "🐯"]),
        new("des fruits", "fruits", "فواكه", ["🍎", "🍌", "🍓", "🍇", "🍉", "🍒", "🍐", "🍍"]),
        new("des véhicules", "vehicles", "وسائل نقل", ["🚗", "🚲", "✈️", "🚀", "🚌", "⛵", "🚂", "🚁"]),
        new("la météo", "weather", "حالات الطقس", ["☀️", "🌧️", "❄️", "⛅", "🌈", "⚡", "🌪️", "🌤️"]),
        new("des légumes", "vegetables", "خضروات", ["🥕", "🥦", "🌽", "🥔", "🍆", "🥒", "🫑", "🧅"]),
        new("des sports", "sports", "رياضات", ["⚽", "🏀", "🎾", "🏈", "🏐", "⚾", "🏓", "🥊"])
    ];

    public static readonly IReadOnlyList<string> Shapes = ["🔴", "🔵", "🟢", "🟡", "🟣", "🟠", "⭐", "🔺"];
}
