using System.Globalization;
using System.Text;
using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;

namespace EduQuest.Application.Challenges;

/// <summary>Helpers shared by every question generator.</summary>
public static class QuestionBuilder
{
    public static string T(GameLanguage lang, string fr, string en, string ar) => lang switch
    {
        GameLanguage.English => en,
        GameLanguage.Arabic => ar,
        _ => fr
    };

    /// <summary>Shuffles the correct answer among distractors and builds the domain question.</summary>
    public static ChallengeQuestion Create(Subject subject, string prompt, string? visual, string correct,
        IEnumerable<string> distractors, string explanation, IRandomSource rng, string skillCode = "")
    {
        var options = new List<string> { correct };
        foreach (var d in distractors)
        {
            if (options.Count == 4) break;
            if (!options.Contains(d, StringComparer.OrdinalIgnoreCase)) options.Add(d);
        }
        rng.Shuffle(options);
        return new ChallengeQuestion(subject, prompt, visual, options, options.IndexOf(correct), explanation, skillCode);
    }

    /// <summary>Plausible wrong numbers close to the answer (classic mistakes: off by one, off by ten…).</summary>
    public static IEnumerable<string> NumericDistractors(int answer, IRandomSource rng, int spread = 3)
    {
        var candidates = new HashSet<int>();
        int[] offsets = [1, -1, 2, -2, 10, -10, spread, -spread];
        var shuffled = offsets.ToList();
        rng.Shuffle(shuffled);
        foreach (var offset in shuffled)
        {
            var value = answer + offset;
            if (value >= 0 && value != answer) candidates.Add(value);
            if (candidates.Count == 3) break;
        }
        var extra = 3;
        while (candidates.Count < 3)
        {
            candidates.Add(answer + extra++);
        }
        return candidates.Select(c => c.ToString(CultureInfo.InvariantCulture));
    }

    public static string RemoveDiacritics(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
