using EduQuest.Domain.Common;
using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Catalog;

/// <summary>
/// An item the child can buy with coins. <see cref="Code"/> is also the 3D model key used by the client renderer.
/// </summary>
public sealed record AccessoryDefinition(
    string Code,
    AccessorySlot Slot,
    int Price,
    int RequiredLevel,
    Rarity Rarity,
    string Emoji,
    LocalizedText Name);

public static class AccessoryCatalog
{
    public static readonly IReadOnlyList<AccessoryDefinition> Items =
    [
        // Head
        new("cap_blue", AccessorySlot.Head, 30, 1, Rarity.Common, "🧢", new("Casquette bleue", "Blue cap", "قبعة زرقاء")),
        new("flower_crown", AccessorySlot.Head, 60, 1, Rarity.Common, "🌼", new("Couronne de fleurs", "Flower crown", "تاج من الزهور")),
        new("hat_pirate", AccessorySlot.Head, 90, 2, Rarity.Rare, "🏴‍☠️", new("Chapeau de pirate", "Pirate hat", "قبعة القرصان")),
        new("hat_wizard", AccessorySlot.Head, 160, 4, Rarity.Epic, "🧙", new("Chapeau de magicien", "Wizard hat", "قبعة الساحر")),
        new("helmet_astronaut", AccessorySlot.Head, 260, 5, Rarity.Epic, "👩‍🚀", new("Casque d'astronaute", "Astronaut helmet", "خوذة رائد الفضاء")),
        new("crown_gold", AccessorySlot.Head, 350, 6, Rarity.Legendary, "👑", new("Couronne dorée", "Golden crown", "تاج ذهبي")),
        // Back
        new("backpack", AccessorySlot.Back, 50, 1, Rarity.Common, "🎒", new("Sac d'explorateur", "Explorer backpack", "حقيبة المستكشف")),
        new("cape_red", AccessorySlot.Back, 120, 3, Rarity.Rare, "🦸", new("Cape de héros", "Hero cape", "عباءة البطل")),
        new("wings_fairy", AccessorySlot.Back, 220, 5, Rarity.Epic, "🧚", new("Ailes de fée", "Fairy wings", "أجنحة الجنية")),
        new("jetpack", AccessorySlot.Back, 420, 8, Rarity.Legendary, "🚀", new("Jetpack", "Jetpack", "حقيبة نفّاثة")),
        // Pets
        new("pet_turtle", AccessorySlot.Pet, 100, 1, Rarity.Common, "🐢", new("Tortue Tico", "Tico the turtle", "السلحفاة تيكو")),
        new("pet_cat", AccessorySlot.Pet, 130, 2, Rarity.Rare, "🐱", new("Chaton Moka", "Moka the kitten", "القطة موكا")),
        new("pet_parrot", AccessorySlot.Pet, 170, 3, Rarity.Rare, "🦜", new("Perroquet Coco", "Coco the parrot", "الببغاء كوكو")),
        new("pet_dragon", AccessorySlot.Pet, 500, 7, Rarity.Legendary, "🐉", new("Bébé dragon", "Baby dragon", "التنين الصغير")),
        // Outfits (body colour / material)
        new("outfit_ocean", AccessorySlot.Outfit, 40, 1, Rarity.Common, "🌊", new("Tenue océan", "Ocean outfit", "زيّ المحيط")),
        new("outfit_sunset", AccessorySlot.Outfit, 40, 1, Rarity.Common, "🌅", new("Tenue coucher de soleil", "Sunset outfit", "زيّ الغروب")),
        new("outfit_forest", AccessorySlot.Outfit, 40, 2, Rarity.Common, "🍀", new("Tenue forêt", "Forest outfit", "زيّ الغابة")),
        new("outfit_galaxy", AccessorySlot.Outfit, 200, 5, Rarity.Epic, "🌌", new("Tenue galaxie", "Galaxy outfit", "زيّ المجرّة")),
        new("outfit_gold", AccessorySlot.Outfit, 380, 9, Rarity.Legendary, "✨", new("Tenue en or", "Golden outfit", "الزيّ الذهبي")),
        // Trails
        new("trail_bubbles", AccessorySlot.Trail, 90, 2, Rarity.Rare, "🫧", new("Traînée de bulles", "Bubble trail", "أثر الفقاعات")),
        new("trail_sparkles", AccessorySlot.Trail, 180, 4, Rarity.Epic, "🌟", new("Traînée d'étoiles", "Sparkle trail", "أثر النجوم"))
    ];

    public static AccessoryDefinition? Find(string code) =>
        Items.FirstOrDefault(i => string.Equals(i.Code, code, StringComparison.OrdinalIgnoreCase));
}
