using EduQuest.Application.Hints;
using EduQuest.Application.Services;
using EduQuest.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Controllers;

/// <summary>Server-authoritative challenges: start → answer each question → complete to receive rewards.</summary>
[Route("api/players/{playerId:guid}/challenges")]
public sealed class ChallengesController(IChallengeService challenges, IHintService hints) : ApiControllerBase
{
    [HttpPost]
    [ProducesResponseType<ChallengeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status423Locked)]
    public async Task<ActionResult<ChallengeDto>> Start(Guid playerId, StartChallengeRequest request, CancellationToken ct) =>
        Ok(await challenges.StartAsync(AccountId, playerId, request, ct));

    [HttpPost("{sessionId:guid}/answers")]
    public async Task<ActionResult<AnswerResultDto>> Answer(Guid playerId, Guid sessionId, AnswerRequest request, CancellationToken ct) =>
        Ok(await challenges.AnswerAsync(AccountId, playerId, sessionId, request, ct));

    [HttpPost("{sessionId:guid}/complete")]
    public async Task<ActionResult<ChallengeResultDto>> Complete(Guid playerId, Guid sessionId, CancellationToken ct) =>
        Ok(await challenges.CompleteAsync(AccountId, playerId, sessionId, ct));

    /// <summary>One guarded hint per question (AI companion when configured, offline templates otherwise).</summary>
    [HttpPost("{sessionId:guid}/hint")]
    [ProducesResponseType<HintDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HintDto>> Hint(Guid playerId, Guid sessionId, HintRequest request, CancellationToken ct) =>
        Ok(await hints.GetHintAsync(AccountId, playerId, sessionId, request, ct));
}
