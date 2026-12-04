using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Application.Mapping;
using EduQuest.Contracts;

namespace EduQuest.Application.Services;

public interface IPrivacyService
{
    Task<AccountExportDto> ExportAsync(Guid accountId, CancellationToken ct);
    Task DeleteAccountAsync(Guid accountId, DeleteAccountRequest request, CancellationToken ct);
}

/// <summary>GDPR rights: access (full JSON export) and erasure (account, profiles, classrooms and history).</summary>
public sealed class PrivacyService(
    IAccountRepository accounts,
    IPlayerRepository players,
    IClassroomRepository classrooms,
    IChallengeSessionRepository sessions,
    IPasswordHasher hasher,
    IUnitOfWork uow,
    IClock clock) : IPrivacyService
{
    public async Task<AccountExportDto> ExportAsync(Guid accountId, CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(accountId, ct) ?? throw new NotFoundException("account");
        var exported = new List<PlayerExportDto>();
        foreach (var player in await players.ListByOwnerAsync(accountId, ct))
        {
            var completed = await sessions.ListCompletedAsync(player.Id, 10_000, ct);
            exported.Add(new PlayerExportDto(
                player.ToSettings(), player.Level, player.Xp, player.Coins, player.TotalStars,
                player.Achievements.Select(a => a.Code).ToList(),
                player.OwnedAccessories.Select(o => o.Code).ToList(),
                player.SkillStats(),
                LearningAnalytics.Recent(player, completed, int.MaxValue)));
        }
        return new AccountExportDto(clock.UtcNow, account.Email, account.DisplayName, account.Role.ToContract(), account.CreatedAtUtc, exported);
    }

    public async Task DeleteAccountAsync(Guid accountId, DeleteAccountRequest request, CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(accountId, ct) ?? throw new NotFoundException("account");
        if (!hasher.Verify(request.Password ?? string.Empty, account.PasswordHash))
            throw new UnauthorizedException("Password confirmation failed.");

        foreach (var player in await players.ListByOwnerAsync(accountId, ct)) players.Remove(player); // sessions cascade
        foreach (var classroom in await classrooms.ListByOwnerAsync(accountId, ct)) classrooms.Remove(classroom);
        accounts.Remove(account);
        await uow.SaveChangesAsync(ct);
    }
}

public interface IDataRetentionService
{
    Task<int> PurgeAsync(CancellationToken ct);
}

/// <summary>Storage limitation (GDPR art. 5): old challenge history and abandoned challenges are deleted automatically.</summary>
public sealed class DataRetentionService(IChallengeSessionRepository sessions, IClock clock, RetentionOptions options) : IDataRetentionService
{
    public Task<int> PurgeAsync(CancellationToken ct) =>
        sessions.DeleteOlderThanAsync(clock.UtcNow.AddDays(-options.CompletedSessionDays), clock.UtcNow.AddDays(-options.AbandonedSessionDays), ct);
}

public sealed class RetentionOptions
{
    public const string SectionName = "Retention";
    public int CompletedSessionDays { get; set; } = 365;
    public int AbandonedSessionDays { get; set; } = 2;
}
