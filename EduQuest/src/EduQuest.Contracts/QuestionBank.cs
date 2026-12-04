namespace EduQuest.Contracts;

public sealed record CustomQuestionDto(
    Guid Id,
    SubjectKind Subject,
    string SkillCode,
    Lang Language,
    int MinDifficulty,
    int MaxDifficulty,
    string Prompt,
    string? Visual,
    string CorrectAnswer,
    IReadOnlyList<string> Distractors,
    string Explanation,
    bool IsActive,
    DateTime UpdatedAtUtc);

public sealed record UpsertQuestionRequest(
    SubjectKind Subject,
    string SkillCode,
    Lang Language,
    int MinDifficulty,
    int MaxDifficulty,
    string Prompt,
    string? Visual,
    string CorrectAnswer,
    IReadOnlyList<string> Distractors,
    string Explanation,
    bool IsActive = true);

public sealed record QuestionPageDto(IReadOnlyList<CustomQuestionDto> Items, int Total, int Page, int PageSize);

/// <summary>CSV import: columns subject;skill;language;min;max;prompt;visual;answer;wrong1;wrong2;wrong3;explanation.</summary>
public sealed record ImportCsvRequest(string Csv);

public sealed record ImportErrorDto(int Line, string Message);

public sealed record ImportReportDto(int Created, int Rejected, IReadOnlyList<ImportErrorDto> Errors);

public sealed record SkillInfoDto(string Code, string Name, string Emoji, SubjectKind Subject);
