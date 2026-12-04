using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Common;

/// <summary>Trilingual value object used by the static game catalogs (French, English, Arabic).</summary>
public sealed record LocalizedText(string Fr, string En, string? Ar = null)
{
    public string Get(GameLanguage language) => language switch
    {
        GameLanguage.English => En,
        GameLanguage.Arabic => Ar ?? Fr,
        _ => Fr
    };
}
