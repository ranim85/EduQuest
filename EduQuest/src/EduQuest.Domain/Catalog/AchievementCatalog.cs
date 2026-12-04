using EduQuest.Domain.Common;
using EduQuest.Domain.Entities;

namespace EduQuest.Domain.Catalog;

public sealed record AchievementDefinition(
    string Code,
    string Emoji,
    int RewardCoins,
    LocalizedText Name,
    LocalizedText Description,
    Func<Player, bool> IsSatisfiedBy);

/// <summary>Badges unlocked automatically when the player state satisfies a condition.</summary>
public static class AchievementCatalog
{
    public static readonly IReadOnlyList<AchievementDefinition> Items = Build();

    public static AchievementDefinition? Find(string code) =>
        Items.FirstOrDefault(a => a.Code == code);

    private static List<AchievementDefinition> Build()
    {
        var list = new List<AchievementDefinition>
        {
            new("first_quest", "🚩", 10, new("Premiers pas", "First steps", "الخطوات الأولى"),
                new("Termine ton premier défi.", "Finish your first challenge.", "أنهِ تحدّيك الأول."),
                p => p.SessionsCompleted >= 1),
            new("perfect_run", "💯", 20, new("Sans faute !", "Flawless!", "بلا أخطاء!"),
                new("Réponds juste à toutes les questions d'un défi.", "Answer every question of a challenge correctly.", "أجب عن كل أسئلة التحدّي إجابة صحيحة."),
                p => p.PerfectSessions >= 1),
            new("ten_sessions", "🔟", 30, new("Explorateur assidu", "Keen explorer", "مستكشف مثابر"),
                new("Termine 10 défis.", "Finish 10 challenges.", "أنهِ 10 تحدّيات."),
                p => p.SessionsCompleted >= 10),
            new("stars_10", "⭐", 25, new("Collectionneur d'étoiles", "Star collector", "جامع النجوم"),
                new("Gagne 10 étoiles.", "Earn 10 stars.", "اجمع 10 نجوم."),
                p => p.TotalStars >= 10),
            new("stars_40", "🌟", 60, new("Pluie d'étoiles", "Star shower", "مطر النجوم"),
                new("Gagne 40 étoiles.", "Earn 40 stars.", "اجمع 40 نجمة."),
                p => p.TotalStars >= 40),
            new("coins_500", "💰", 40, new("Petit trésorier", "Little treasurer", "أمين الخزنة الصغير"),
                new("Gagne 500 pièces au total.", "Earn 500 coins in total.", "اربح 500 قطعة نقدية في المجموع."),
                p => p.LifetimeCoins >= 500),
            new("first_purchase", "🛍️", 10, new("Premier achat", "First purchase", "أول عملية شراء"),
                new("Achète un accessoire à la boutique.", "Buy an accessory in the shop.", "اشترِ إكسسوارًا من المتجر."),
                p => p.OwnedAccessories.Count >= 1),
            new("fashion_5", "🎩", 40, new("Star de la mode", "Fashion star", "نجم الموضة"),
                new("Possède 5 accessoires.", "Own 5 accessories.", "امتلك 5 إكسسوارات."),
                p => p.OwnedAccessories.Count >= 5),
            new("streak_3", "🔥", 30, new("Régulier", "On a roll", "مواظب"),
                new("Ouvre le coffre du jour 3 jours de suite.", "Open the daily chest 3 days in a row.", "افتح صندوق اليوم 3 أيام متتالية."),
                p => p.StreakDays >= 3),
            new("island_tour", "🧭", 25, new("Tour de l'île", "Island tour", "جولة الجزيرة"),
                new("Joue 3 matières différentes dans la même journée.", "Play 3 different subjects in one day.", "العب 3 مواد مختلفة في يوم واحد."),
                p => p.DailyQuestsCompleted >= 1),
            new("all_keys", "🗝️", 60, new("Gardien des clés", "Keeper of the keys", "حارس المفاتيح"),
                new("Gagne les 4 clés de cristal et ouvre le château.", "Earn the 4 crystal keys and open the castle.", "اجمع مفاتيح الكريستال الأربعة وافتح القلعة."),
                p => p.KeysEarned >= WorldCatalog.KeysTotal),
            new("reviewer", "🔁", 40, new("Bonne mémoire", "Good memory", "ذاكرة قوية"),
                new("Réussis 5 révisions de notions oubliées.", "Pass 5 reviews of forgotten skills.", "انجح في 5 مراجعات لمهارات منسية."),
                p => p.ReviewsPassed >= 5),
            new("level_5", "🥈", 50, new("Niveau 5", "Level 5", "المستوى 5"),
                new("Atteins le niveau 5.", "Reach level 5.", "اصل إلى المستوى 5."),
                p => p.Level >= 5),
            new("level_10", "🥇", 100, new("Niveau 10", "Level 10", "المستوى 10"),
                new("Atteins le niveau 10.", "Reach level 10.", "اصل إلى المستوى 10."),
                p => p.Level >= 10)
        };

        foreach (var zone in WorldCatalog.Zones)
        {
            var zoneCode = zone.Code;
            list.Add(new($"master_{zoneCode}", "🏆", 75,
                new($"Maître : {zone.Name.Fr}", $"Master: {zone.Name.En}", $"سيّد: {zone.Name.Ar}"),
                new("Obtiens 3 étoiles à toutes les stations de la zone.", "Get 3 stars on every station of the zone.", "احصل على 3 نجوم في كل محطات المنطقة."),
                p => p.IsZoneMastered(zoneCode)));
        }

        return list;
    }
}
