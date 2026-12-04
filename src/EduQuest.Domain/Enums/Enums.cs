namespace EduQuest.Domain.Enums;

/// <summary>Learning domain covered by a zone of the island.</summary>
public enum Subject
{
    Math = 1,
    Language = 2,
    Logic = 3,
    Science = 4,
    /// <summary>Boss zone: questions drawn from every subject.</summary>
    Mixed = 5
}

public enum GameLanguage
{
    French = 1,
    English = 2,
    Arabic = 3
}

public enum AccountRole
{
    Parent = 1,
    Teacher = 2,
    Admin = 3
}

/// <summary>Leitner boxes used by spaced repetition (1 = review tomorrow … 5 = review in a month).</summary>
public enum ReviewBox
{
    Box1 = 1,
    Box2 = 2,
    Box3 = 3,
    Box4 = 4,
    Box5 = 5
}

/// <summary>Parent override applied on top of the age-based difficulty.</summary>
public enum DifficultyPreference
{
    Easier = -1,
    Normal = 0,
    Harder = 1
}

/// <summary>Age bands used for labels and default content. The game supports 4 to 12 years.</summary>
public enum AgeBand
{
    Explorer = 1,   // 4-5
    Adventurer = 2, // 6-7
    Champion = 3,   // 8-10
    Master = 4      // 11-12
}

public enum AccessorySlot
{
    Head = 1,
    Back = 2,
    Pet = 3,
    Outfit = 4,
    Trail = 5
}

public enum Rarity
{
    Common = 1,
    Rare = 2,
    Epic = 3,
    Legendary = 4
}
