using System.Globalization;
using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Application.Mapping;
using EduQuest.Contracts;
using EduQuest.Domain.Catalog;
using EduQuest.Domain.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;

namespace EduQuest.Application.QuestionBank;

public interface IQuestionBankService
{
    Task<QuestionPageDto> SearchAsync(Guid adminId, SubjectKind? subject, Lang? language, string? search, bool? active, int page, int pageSize, CancellationToken ct);
    Task<CustomQuestionDto> CreateAsync(Guid adminId, UpsertQuestionRequest request, CancellationToken ct);
    Task<CustomQuestionDto> UpdateAsync(Guid adminId, Guid id, UpsertQuestionRequest request, CancellationToken ct);
    Task DeleteAsync(Guid adminId, Guid id, CancellationToken ct);
    Task<ImportReportDto> ImportCsvAsync(Guid adminId, ImportCsvRequest request, CancellationToken ct);
    IReadOnlyList<SkillInfoDto> Skills(Lang language);
}

/// <summary>Curated content managed by administrators, validated by the domain, importable from a spreadsheet.</summary>
public sealed class QuestionBankService(
    IAccountRepository accounts,
    ICustomQuestionRepository questions,
    IUnitOfWork uow,
    IClock clock) : IQuestionBankService
{
    public const int MaxImportRows = 1000;
    public const string CsvHeader = "subject;skill;language;min;max;prompt;visual;answer;wrong1;wrong2;wrong3;explanation";

    public async Task<QuestionPageDto> SearchAsync(Guid adminId, SubjectKind? subject, Lang? language, string? search, bool? active,
        int page, int pageSize, CancellationToken ct)
    {
        await EnsureAdminAsync(adminId, ct);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await questions.SearchAsync(
            new QuestionQuery(subject?.ToDomain(), language?.ToDomain(), string.IsNullOrWhiteSpace(search) ? null : search.Trim(), active, page, pageSize), ct);
        return new QuestionPageDto(items.Select(q => q.ToDto()).ToList(), total, page, pageSize);
    }

    public async Task<CustomQuestionDto> CreateAsync(Guid adminId, UpsertQuestionRequest r, CancellationToken ct)
    {
        await EnsureAdminAsync(adminId, ct);
        var question = CustomQuestion.Create(adminId, r.Subject.ToDomain(), r.SkillCode, r.Language.ToDomain(), r.MinDifficulty,
            r.MaxDifficulty, r.Prompt, r.Visual, r.CorrectAnswer, r.Distractors, r.Explanation, clock.UtcNow);
        if (!r.IsActive)
            question.Update(question.Subject, question.SkillCode, question.Language, question.MinDifficulty, question.MaxDifficulty,
                question.Prompt, question.Visual, question.CorrectAnswer, question.Distractors, question.Explanation, false, clock.UtcNow);
        questions.Add(question);
        await uow.SaveChangesAsync(ct);
        return question.ToDto();
    }

    public async Task<CustomQuestionDto> UpdateAsync(Guid adminId, Guid id, UpsertQuestionRequest r, CancellationToken ct)
    {
        await EnsureAdminAsync(adminId, ct);
        var question = await questions.GetAsync(id, ct) ?? throw new NotFoundException("question");
        question.Update(r.Subject.ToDomain(), r.SkillCode, r.Language.ToDomain(), r.MinDifficulty, r.MaxDifficulty, r.Prompt, r.Visual,
            r.CorrectAnswer, r.Distractors, r.Explanation, r.IsActive, clock.UtcNow);
        await uow.SaveChangesAsync(ct);
        return question.ToDto();
    }

    public async Task DeleteAsync(Guid adminId, Guid id, CancellationToken ct)
    {
        await EnsureAdminAsync(adminId, ct);
        var question = await questions.GetAsync(id, ct) ?? throw new NotFoundException("question");
        questions.Remove(question);
        await uow.SaveChangesAsync(ct);
    }

    /// <summary>All-or-nothing per row: valid rows are created, invalid ones are reported with their line number.</summary>
    public async Task<ImportReportDto> ImportCsvAsync(Guid adminId, ImportCsvRequest request, CancellationToken ct)
    {
        await EnsureAdminAsync(adminId, ct);
        var rows = CsvReader.Parse(request.Csv ?? string.Empty);
        if (rows.Count == 0) throw ValidationException.For("csv", "The file is empty.");

        var dataRows = IsHeader(rows[0].Fields) ? rows.Skip(1).ToList() : rows.ToList();
        if (dataRows.Count > MaxImportRows) throw ValidationException.For("csv", $"At most {MaxImportRows} rows per import.");

        var errors = new List<ImportErrorDto>();
        var created = 0;
        foreach (var (line, f) in dataRows)
        {
            try
            {
                if (f.Count < 11) throw new FormatException($"expected at least 11 columns, found {f.Count}");
                var question = CustomQuestion.Create(adminId,
                    ParseSubject(f[0]), f[1].Trim(), ParseLanguage(f[2]),
                    ParseInt(f[3], "min"), ParseInt(f[4], "max"),
                    f[5], f[6], f[7], [f[8], f[9], f[10]], f.Count > 11 ? f[11] : string.Empty, clock.UtcNow);
                questions.Add(question);
                created++;
            }
            catch (Exception ex) when (ex is DomainException or FormatException)
            {
                errors.Add(new ImportErrorDto(line, ex.Message));
            }
        }

        if (created > 0) await uow.SaveChangesAsync(ct);
        return new ImportReportDto(created, errors.Count, errors.Take(200).ToList());
    }

    public IReadOnlyList<SkillInfoDto> Skills(Lang language) =>
        SkillCatalog.Items.Select(s => new SkillInfoDto(s.Code, s.Name.Get(language.ToDomain()), s.Emoji, s.Subject.ToContract())).ToList();

    private static bool IsHeader(IReadOnlyList<string> fields) =>
        fields.Count > 0 && fields[0].Trim().Equals("subject", StringComparison.OrdinalIgnoreCase);

    private static Subject ParseSubject(string value) => value.Trim().ToLowerInvariant() switch
    {
        "math" or "maths" or "mathématiques" => Subject.Math,
        "language" or "lecture" or "langue" or "reading" => Subject.Language,
        "logic" or "logique" => Subject.Logic,
        "science" or "sciences" => Subject.Science,
        var other => throw new FormatException($"unknown subject '{other}'")
    };

    private static GameLanguage ParseLanguage(string value) => value.Trim().ToLowerInvariant() switch
    {
        "fr" or "french" or "français" => GameLanguage.French,
        "en" or "english" or "anglais" => GameLanguage.English,
        "ar" or "arabic" or "arabe" => GameLanguage.Arabic,
        var other => throw new FormatException($"unknown language '{other}'")
    };

    private static int ParseInt(string value, string column) =>
        int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
            ? n
            : throw new FormatException($"'{column}' must be a number");

    private async Task EnsureAdminAsync(Guid accountId, CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(accountId, ct) ?? throw new NotFoundException("account");
        if (account.Role != AccountRole.Admin) throw new ForbiddenException("Only administrators can manage the question bank.");
    }
}
