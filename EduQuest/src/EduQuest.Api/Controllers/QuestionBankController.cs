using EduQuest.Api.Security;
using EduQuest.Application.QuestionBank;
using EduQuest.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Controllers;

/// <summary>Administrator question bank: curated questions mixed into challenges, with bulk CSV import.</summary>
[Route("api/admin/questions")]
[Authorize(Policy = AppRoles.AdminPolicy)]
public sealed class QuestionBankController(IQuestionBankService bank) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<QuestionPageDto>> Search(
        [FromQuery] SubjectKind? subject, [FromQuery] Lang? language, [FromQuery] string? search,
        [FromQuery] bool? active, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Ok(await bank.SearchAsync(AccountId, subject, language, search, active, page, pageSize, ct));

    [HttpPost]
    public async Task<ActionResult<CustomQuestionDto>> Create(UpsertQuestionRequest request, CancellationToken ct) =>
        Ok(await bank.CreateAsync(AccountId, request, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CustomQuestionDto>> Update(Guid id, UpsertQuestionRequest request, CancellationToken ct) =>
        Ok(await bank.UpdateAsync(AccountId, id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await bank.DeleteAsync(AccountId, id, ct);
        return NoContent();
    }

    /// <summary>Imports up to 1000 rows; every row is validated and errors are reported per line.</summary>
    [HttpPost("import")]
    [RequestSizeLimit(1_000_000)]
    public async Task<ActionResult<ImportReportDto>> Import(ImportCsvRequest request, CancellationToken ct) =>
        Ok(await bank.ImportCsvAsync(AccountId, request, ct));

    [HttpGet("template")]
    [Produces("text/csv")]
    public IActionResult Template() =>
        File(System.Text.Encoding.UTF8.GetBytes(QuestionBankService.CsvHeader + "\n" +
             "Science;sci.space;En;2;6;Which planet do we live on?;🌍;Earth;Mars;Venus;Jupiter;Earth is the third planet.\n"),
             "text/csv", "eduquest-questions-template.csv");
}

/// <summary>The skill catalogue (33 skills), used by the dashboards and the question editor.</summary>
[Route("api/skills")]
public sealed class SkillsController(IQuestionBankService bank) : ApiControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyList<SkillInfoDto>> List([FromQuery] Lang language = Lang.En) => Ok(bank.Skills(language));
}
