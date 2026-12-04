using EduQuest.Domain.Catalog;
using EduQuest.Domain.Common;
using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Entities;

/// <summary>
/// A question written by an administrator (or imported from CSV) that complements the generated content.
/// Validation lives here so the admin UI, the CSV import and the API share exactly the same rules.
/// </summary>
public sealed class CustomQuestion : Entity
{
    private CustomQuestion() { } // EF Core

    public Subject Subject { get; private set; }
    public string SkillCode { get; private set; } = string.Empty;
    public GameLanguage Language { get; private set; }
    public int MinDifficulty { get; private set; }
    public int MaxDifficulty { get; private set; }
    public string Prompt { get; private set; } = string.Empty;
    public string? Visual { get; private set; }
    public string CorrectAnswer { get; private set; } = string.Empty;
    public IReadOnlyList<string> Distractors { get; private set; } = [];
    public string Explanation { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public Guid CreatedByAccountId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public static CustomQuestion Create(Guid authorId, Subject subject, string skillCode, GameLanguage language,
        int minDifficulty, int maxDifficulty, string prompt, string? visual, string correctAnswer,
        IEnumerable<string> distractors, string explanation, DateTime nowUtc)
    {
        var q = new CustomQuestion { CreatedByAccountId = authorId, CreatedAtUtc = nowUtc };
        q.Update(subject, skillCode, language, minDifficulty, maxDifficulty, prompt, visual, correctAnswer, distractors, explanation, true, nowUtc);
        return q;
    }

    public void Update(Subject subject, string skillCode, GameLanguage language, int minDifficulty, int maxDifficulty,
        string prompt, string? visual, string correctAnswer, IEnumerable<string> distractors, string explanation,
        bool isActive, DateTime nowUtc)
    {
        static string Clean(string? s) => (s ?? string.Empty).Trim();
        var errors = new List<string>();

        if (subject is Subject.Mixed || !Enum.IsDefined(subject)) errors.Add("subject must be Math, Language, Logic or Science");
        var skill = Clean(skillCode);
        if (skill.Length > 0 && SkillCatalog.SubjectOf(skill) != subject) errors.Add($"skill '{skill}' does not belong to {subject}");
        if (!Enum.IsDefined(language)) errors.Add("unknown language");
        if (minDifficulty is < 1 or > 10 || maxDifficulty is < 1 or > 10 || minDifficulty > maxDifficulty)
            errors.Add("difficulty range must be within 1..10 with min ≤ max");

        var p = Clean(prompt);
        if (p.Length is < 3 or > 300) errors.Add("prompt must contain 3 to 300 characters");
        var answer = Clean(correctAnswer);
        if (answer.Length is < 1 or > 80) errors.Add("answer must contain 1 to 80 characters");

        var wrong = (distractors ?? []).Select(Clean).Where(d => d.Length > 0).ToList();
        if (wrong.Count != 3) errors.Add("exactly 3 wrong answers are required");
        if (wrong.Any(d => d.Length > 80)) errors.Add("wrong answers must be 80 characters or fewer");
        if (wrong.Append(answer).Distinct(StringComparer.OrdinalIgnoreCase).Count() != wrong.Count + 1)
            errors.Add("answers must all be different");

        var e = Clean(explanation);
        if (e.Length > 300) errors.Add("explanation must be 300 characters or fewer");
        var v = Clean(visual);
        if (v.Length > 120) errors.Add("visual must be 120 characters or fewer");

        if (errors.Count > 0) throw new DomainException(DomainErrors.InvalidQuestion, string.Join("; ", errors));

        Subject = subject;
        SkillCode = skill;
        Language = language;
        MinDifficulty = minDifficulty;
        MaxDifficulty = maxDifficulty;
        Prompt = p;
        Visual = v.Length == 0 ? null : v;
        CorrectAnswer = answer;
        Distractors = wrong;
        Explanation = e;
        IsActive = isActive;
        UpdatedAtUtc = nowUtc;
    }

    public bool Fits(Subject subject, GameLanguage language, int difficulty) =>
        IsActive && Subject == subject && Language == language && difficulty >= MinDifficulty && difficulty <= MaxDifficulty;
}
