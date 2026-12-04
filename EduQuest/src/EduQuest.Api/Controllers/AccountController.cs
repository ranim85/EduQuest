using EduQuest.Application.Services;
using EduQuest.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Controllers;

/// <summary>GDPR rights of the signed-in adult: access/portability (export) and erasure (delete).</summary>
[Route("api/account")]
public sealed class AccountController(IPrivacyService privacy) : ApiControllerBase
{
    /// <summary>Everything stored about the account and its children, as a downloadable JSON document.</summary>
    [HttpGet("export")]
    [ProducesResponseType<AccountExportDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        var export = await privacy.ExportAsync(AccountId, ct);
        Response.Headers.ContentDisposition = $"attachment; filename=\"eduquest-export-{DateTime.UtcNow:yyyyMMdd}.json\"";
        return Ok(export);
    }

    /// <summary>Deletes the account, its children, classes and history. Requires the password again.</summary>
    [HttpPost("delete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(DeleteAccountRequest request, CancellationToken ct)
    {
        await privacy.DeleteAccountAsync(AccountId, request, ct);
        return NoContent();
    }
}
