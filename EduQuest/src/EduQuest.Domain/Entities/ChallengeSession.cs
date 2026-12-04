using EduQuest.Domain.Common;
using EduQuest.Domain.Enums;
using EduQuest.Domain.Rules;

namespace EduQuest.Domain.Entities;

/// <summary>
/// A server-side challenge: questions are generated and graded by the server, the client never
/// receives the correct answers up front (no cheating by inspecting network traffic).
/// </summary>
public sealed class ChallengeSession : Entity
{
    private readonly List<ChallengeQuestion> _questions = [];

    private ChallengeSession() { } // EF Core

    public Guid PlayerId { get; private set; }
    public string ZoneCode { get; private set; } = string.Empty;
    public int StationIndex { get; private set; }
    public Subject Subject { get; private set; }
    public int Difficulty { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public int CorrectCount { get; private set; }
    public int Stars { get; private set; }

    public IReadOnlyList<ChallengeQuestion> Questions => _questions.AsReadOnly();
    public bool IsCompleted => CompletedAtUtc.HasValue;

    public static ChallengeSession Start(Guid playerId, string zoneCode, int stationIndex, Subject subject,
        int difficulty, IEnumerable<ChallengeQuestion> questions, DateTime nowUtc)
    {
        var session = new ChallengeSession
        {
            PlayerId = playerId,
            ZoneCode = zoneCode,
            StationIndex = stationIndex,
            Subject = subject,
            Difficulty = difficulty,
            CreatedAtUtc = nowUtc
        };
        var index = 0;
        foreach (var q in questions)
        {
            q.AssignIndex(index++);
            session._questions.Add(q);
        }
        if (session._questions.Count == 0) throw new ArgumentException("A challenge needs at least one question.");
        return session;
    }

    public bool IsExpired(DateTime nowUtc) => nowUtc - CreatedAtUtc > ProgressionRules.ChallengeLifetime;

    public ChallengeQuestion Answer(int questionIndex, int answerIndex, DateTime nowUtc)
    {
        EnsureActive(nowUtc);
        var question = _questions.FirstOrDefault(q => q.Index == questionIndex)
            ?? throw new DomainException(DomainErrors.InvalidAnswer, "Unknown question.");
        question.Answer(answerIndex);
        return question;
    }

    /// <summary>One hint per question, only before answering. Hints are tracked for analytics, never penalised.</summary>
    public ChallengeQuestion UseHint(int questionIndex, DateTime nowUtc)
    {
        EnsureActive(nowUtc);
        var question = _questions.FirstOrDefault(q => q.Index == questionIndex)
            ?? throw new DomainException(DomainErrors.InvalidAnswer, "Unknown question.");
        question.MarkHintUsed();
        return question;
    }

    public int HintsUsed => _questions.Count(q => q.HintUsed);

    /// <summary>Closes the session. Unanswered questions count as wrong.</summary>
    public (int Correct, int Total) Complete(DateTime nowUtc)
    {
        EnsureActive(nowUtc);
        CorrectCount = _questions.Count(q => q.IsCorrect == true);
        Stars = ProgressionRules.StarsFor(CorrectCount, _questions.Count);
        CompletedAtUtc = nowUtc;
        return (CorrectCount, _questions.Count);
    }

    private void EnsureActive(DateTime nowUtc)
    {
        if (IsCompleted) throw new DomainException(DomainErrors.SessionCompleted, "This challenge is already finished.");
        if (IsExpired(nowUtc)) throw new DomainException(DomainErrors.SessionExpired, "This challenge has expired.");
    }
}

public sealed class ChallengeQuestion
{
    private ChallengeQuestion() { } // EF Core

    public ChallengeQuestion(Subject subject, string prompt, string? visual, IReadOnlyList<string> options,
        int correctIndex, string explanation, string skillCode = "")
    {
        if (options.Count < 2) throw new ArgumentException("A question needs at least two options.", nameof(options));
        if (correctIndex < 0 || correctIndex >= options.Count) throw new ArgumentOutOfRangeException(nameof(correctIndex));

        Subject = subject;
        Prompt = prompt;
        Visual = visual;
        Options = options.ToList();
        CorrectIndex = correctIndex;
        Explanation = explanation;
        SkillCode = skillCode;
    }

    public int Index { get; private set; }
    public Subject Subject { get; private set; }
    public string Prompt { get; private set; } = string.Empty;
    /// <summary>Optional big visual (emoji row, number sequence…) displayed above the prompt.</summary>
    public string? Visual { get; private set; }
    public IReadOnlyList<string> Options { get; private set; } = [];
    public int CorrectIndex { get; private set; }
    public string Explanation { get; private set; } = string.Empty;
    /// <summary>Fine-grained competency (see SkillCatalog) used for mastery tracking and spaced review.</summary>
    public string SkillCode { get; private set; } = string.Empty;
    /// <summary>True for an interleaved/spaced review question coming from another subject or the review queue.</summary>
    public bool IsReview { get; private set; }
    public bool HintUsed { get; private set; }
    public int? GivenAnswerIndex { get; private set; }

    public string CorrectAnswer => Options[CorrectIndex];

    /// <summary>Tags a freshly generated question with its skill (only if not tagged yet).</summary>
    public ChallengeQuestion WithSkill(string skillCode)
    {
        if (string.IsNullOrEmpty(SkillCode)) SkillCode = skillCode;
        return this;
    }

    public ChallengeQuestion AsReview()
    {
        IsReview = true;
        return this;
    }

    internal void MarkHintUsed()
    {
        if (HintUsed) throw new DomainException(DomainErrors.HintAlreadyUsed, "A hint was already given for this question.");
        if (GivenAnswerIndex.HasValue) throw new DomainException(DomainErrors.QuestionAnswered, "This question was already answered.");
        HintUsed = true;
    }
    public bool? IsCorrect { get; private set; }

    internal void AssignIndex(int index) => Index = index;

    internal void Answer(int answerIndex)
    {
        if (GivenAnswerIndex.HasValue)
            throw new DomainException(DomainErrors.QuestionAnswered, "This question was already answered.");
        if (answerIndex < 0 || answerIndex >= Options.Count)
            throw new DomainException(DomainErrors.InvalidAnswer, "Invalid answer option.");

        GivenAnswerIndex = answerIndex;
        IsCorrect = answerIndex == CorrectIndex;
    }
}
