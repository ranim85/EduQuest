using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Application.Mapping;
using EduQuest.Contracts;
using EduQuest.Domain.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Rules;

namespace EduQuest.Application.Services;

public interface IPlayerService
{
    Task<IReadOnlyList<PlayerSummaryDto>> ListAsync(Guid accountId, CancellationToken ct);
    Task<PlayerSummaryDto> CreateAsync(Guid accountId, CreatePlayerRequest request, CancellationToken ct);
    Task<PlayerSettingsDto> GetSettingsAsync(Guid accountId, Guid playerId, CancellationToken ct);
    Task<PlayerSettingsDto> UpdateSettingsAsync(Guid accountId, Guid playerId, UpdatePlayerSettingsRequest request, CancellationToken ct);
    Task DeleteAsync(Guid accountId, Guid playerId, CancellationToken ct);
    Task<GameStateDto> GetStateAsync(Guid accountId, Guid playerId, CancellationToken ct);
    Task<PlaytimeStatusDto> AddPlaytimeAsync(Guid accountId, Guid playerId, PlaytimeRequest request, CancellationToken ct);
    Task<DailyChestResultDto> ClaimDailyChestAsync(Guid accountId, Guid playerId, CancellationToken ct);
    Task<CollectCoinResultDto> CollectWorldCoinAsync(Guid accountId, Guid playerId, CollectCoinRequest request, CancellationToken ct);
    Task<IReadOnlyList<AchievementDto>> GetAchievementsAsync(Guid accountId, Guid playerId, CancellationToken ct);
}

public sealed class PlayerService(
    IPlayerRepository players,
    IAccountRepository accounts,
    IClassroomRepository classrooms,
    IChallengeSessionRepository sessions,
    IAccountNotifier notifier,
    IUnitOfWork uow,
    IClock clock) : IPlayerService
{
    public async Task<IReadOnlyList<PlayerSummaryDto>> ListAsync(Guid accountId, CancellationToken ct) =>
        (await players.ListByOwnerAsync(accountId, ct)).Where(p => p.ClassroomId is null).Select(p => p.ToSummary()).ToList();

    public async Task<PlayerSummaryDto> CreateAsync(Guid accountId, CreatePlayerRequest request, CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(accountId, ct) ?? throw new NotFoundException("account");
        if (await players.CountByOwnerAsync(accountId, ct) >= account.MaxProfiles)
            throw new DomainException(DomainErrors.TooManyProfiles, $"This account can have up to {account.MaxProfiles} profiles.");

        var player = Player.Create(accountId, request.DisplayName, request.Age, request.Language.ToDomain(),
            request.AvatarColor, clock.UtcNow);
        players.Add(player);
        await uow.SaveChangesAsync(ct);
        return player.ToSummary();
    }

    public async Task<PlayerSettingsDto> GetSettingsAsync(Guid accountId, Guid playerId, CancellationToken ct) =>
        (await players.LoadOwnedAsync(accountId, playerId, ct)).ToSettings();

    public async Task<PlayerSettingsDto> UpdateSettingsAsync(Guid accountId, Guid playerId, UpdatePlayerSettingsRequest request, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        player.UpdateSettings(request.DisplayName, request.Age, request.Language.ToDomain(), request.Difficulty.ToDomain(),
            request.DailyLimitMinutes, request.AvatarColor);
        if (request.Accessibility is { } a)
            player.UpdateAccessibility(a.DyslexiaFriendlyFont, a.HighContrast, a.ReduceMotion, a.LargeText);
        await uow.SaveChangesAsync(ct);
        return player.ToSettings();
    }

    public async Task DeleteAsync(Guid accountId, Guid playerId, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        players.Remove(player);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<GameStateDto> GetStateAsync(Guid accountId, Guid playerId, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var assignments = await AssignmentProgress.ForPlayerAsync(player, classrooms, sessions, clock.Today, ct);
        return player.ToGameState(clock.Today, assignments);
    }

    public async Task<PlaytimeStatusDto> AddPlaytimeAsync(Guid accountId, Guid playerId, PlaytimeRequest request, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var wasLocked = player.IsPlaytimeExceeded(clock.Today);
        player.AddPlaytime(clock.Today, request.Seconds);
        await uow.SaveChangesAsync(ct);

        var locked = player.IsPlaytimeExceeded(clock.Today);
        if (locked && !wasLocked)
        {
            await notifier.NotifyAsync(accountId, new LiveEventDto(LiveEventKinds.PlaytimeLocked, player.Id, player.DisplayName,
                null, 0, 0, 0, player.DailyLimitMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture), clock.UtcNow), ct);
        }
        return new PlaytimeStatusDto(player.PlaytimeMinutes(clock.Today), player.DailyLimitMinutes, locked);
    }

    public async Task<DailyChestResultDto> ClaimDailyChestAsync(Guid accountId, Guid playerId, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var outcome = player.ClaimDailyChest(clock.Today, clock.UtcNow);
        await uow.SaveChangesAsync(ct);
        return new DailyChestResultDto(outcome.Coins, outcome.StreakDays, player.Coins, outcome.NewAchievements.ToDtos(player));
    }

    public async Task<CollectCoinResultDto> CollectWorldCoinAsync(Guid accountId, Guid playerId, CollectCoinRequest request, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var earned = player.CollectWorldCoin(clock.Today, request.Key);
        if (earned > 0) await uow.SaveChangesAsync(ct);
        return new CollectCoinResultDto(earned > 0, player.Coins, player.WorldCoinsCollected(clock.Today).Count,
            ProgressionRules.MaxWorldCoinsPerDay);
    }

    public async Task<IReadOnlyList<AchievementDto>> GetAchievementsAsync(Guid accountId, Guid playerId, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        return Domain.Catalog.AchievementCatalog.Items.ToDtos(player);
    }
}

internal static class PlayerRepositoryExtensions
{
    /// <summary>Loads a player and checks it belongs to the authenticated account (404 otherwise, no existence leak).</summary>
    public static async Task<Player> LoadOwnedAsync(this IPlayerRepository repository, Guid accountId, Guid playerId, CancellationToken ct)
    {
        var player = await repository.GetAsync(playerId, ct);
        if (player is null || player.OwnerAccountId != accountId) throw new NotFoundException("player");
        return player;
    }
}
