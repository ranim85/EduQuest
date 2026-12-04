using EduQuest.Application.Services;
using EduQuest.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Controllers;

/// <summary>Child profiles of the authenticated family: settings, game state and daily rewards.</summary>
[Route("api/players")]
public sealed class PlayersController(IPlayerService players, IStatsService stats) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PlayerSummaryDto>>> List(CancellationToken ct) =>
        Ok(await players.ListAsync(AccountId, ct));

    [HttpPost]
    [ProducesResponseType<PlayerSummaryDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<PlayerSummaryDto>> Create(CreatePlayerRequest request, CancellationToken ct)
    {
        var created = await players.CreateAsync(AccountId, request, ct);
        return CreatedAtAction(nameof(GetState), new { playerId = created.Id }, created);
    }

    [HttpDelete("{playerId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid playerId, CancellationToken ct)
    {
        await players.DeleteAsync(AccountId, playerId, ct);
        return NoContent();
    }

    [HttpGet("{playerId:guid}/settings")]
    public async Task<ActionResult<PlayerSettingsDto>> GetSettings(Guid playerId, CancellationToken ct) =>
        Ok(await players.GetSettingsAsync(AccountId, playerId, ct));

    /// <summary>Parental controls: age (4-12), language, difficulty override, daily screen-time limit.</summary>
    [HttpPut("{playerId:guid}/settings")]
    public async Task<ActionResult<PlayerSettingsDto>> UpdateSettings(Guid playerId, UpdatePlayerSettingsRequest request, CancellationToken ct) =>
        Ok(await players.UpdateSettingsAsync(AccountId, playerId, request, ct));

    /// <summary>Full state needed to render the 3D island and the HUD.</summary>
    [HttpGet("{playerId:guid}/state")]
    public async Task<ActionResult<GameStateDto>> GetState(Guid playerId, CancellationToken ct) =>
        Ok(await players.GetStateAsync(AccountId, playerId, ct));

    /// <summary>Heartbeat sent by the client every minute to enforce the daily limit.</summary>
    [HttpPost("{playerId:guid}/playtime")]
    public async Task<ActionResult<PlaytimeStatusDto>> AddPlaytime(Guid playerId, PlaytimeRequest request, CancellationToken ct) =>
        Ok(await players.AddPlaytimeAsync(AccountId, playerId, request, ct));

    [HttpPost("{playerId:guid}/daily-chest")]
    public async Task<ActionResult<DailyChestResultDto>> ClaimDailyChest(Guid playerId, CancellationToken ct) =>
        Ok(await players.ClaimDailyChestAsync(AccountId, playerId, ct));

    [HttpPost("{playerId:guid}/world-coins")]
    public async Task<ActionResult<CollectCoinResultDto>> CollectCoin(Guid playerId, CollectCoinRequest request, CancellationToken ct) =>
        Ok(await players.CollectWorldCoinAsync(AccountId, playerId, request, ct));

    [HttpGet("{playerId:guid}/achievements")]
    public async Task<ActionResult<IReadOnlyList<AchievementDto>>> Achievements(Guid playerId, CancellationToken ct) =>
        Ok(await players.GetAchievementsAsync(AccountId, playerId, ct));

    /// <summary>Learning analytics for the parent dashboard.</summary>
    [HttpGet("{playerId:guid}/stats")]
    public async Task<ActionResult<PlayerStatsDto>> Stats(Guid playerId, CancellationToken ct) =>
        Ok(await stats.GetAsync(AccountId, playerId, ct));
}
