using EduQuest.Application.Abstractions;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories;

internal sealed class AccountRepository(EduQuestDbContext db) : IAccountRepository
{
    public Task<Account?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<Account?> GetByEmailAsync(string normalizedEmail, CancellationToken ct) =>
        db.Accounts.FirstOrDefaultAsync(a => a.Email == normalizedEmail, ct);

    public void Add(Account account) => db.Accounts.Add(account);

    // Players and classrooms are cascade-deleted by the foreign keys (see configurations).
    public void Remove(Account account) => db.Accounts.Remove(account);
}

internal sealed class PlayerRepository(EduQuestDbContext db) : IPlayerRepository
{
    // Owned collections are loaded automatically with their owner; split queries avoid a cartesian explosion.
    public Task<Player?> GetAsync(Guid id, CancellationToken ct) =>
        db.Players.AsSplitQuery().FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Player>> ListByOwnerAsync(Guid ownerAccountId, CancellationToken ct) =>
        await db.Players.AsNoTracking().AsSplitQuery()
            .Where(p => p.OwnerAccountId == ownerAccountId)
            .OrderBy(p => p.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Player>> ListByClassroomAsync(Guid classroomId, CancellationToken ct) =>
        await db.Players.AsNoTracking().AsSplitQuery()
            .Where(p => p.ClassroomId == classroomId)
            .OrderBy(p => p.DisplayName)
            .ToListAsync(ct);

    public Task<int> CountByOwnerAsync(Guid ownerAccountId, CancellationToken ct) =>
        db.Players.CountAsync(p => p.OwnerAccountId == ownerAccountId, ct);

    public void Add(Player player) => db.Players.Add(player);

    public void Remove(Player player) => db.Players.Remove(player);
}

internal sealed class ChallengeSessionRepository(EduQuestDbContext db) : IChallengeSessionRepository
{
    private const int DeleteBatchSize = 500;

    public Task<ChallengeSession?> GetAsync(Guid id, CancellationToken ct) =>
        db.ChallengeSessions.FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<ChallengeSession>> ListCompletedAsync(Guid playerId, int take, CancellationToken ct) =>
        await db.ChallengeSessions.AsNoTracking()
            .Where(s => s.PlayerId == playerId && s.CompletedAtUtc != null)
            .OrderByDescending(s => s.CompletedAtUtc)
            .Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ChallengeSession>> ListCompletedSinceAsync(
        IReadOnlyCollection<Guid> playerIds, DateTime sinceUtc, CancellationToken ct)
    {
        if (playerIds.Count == 0) return [];
        var ids = playerIds.ToList();
        return await db.ChallengeSessions.AsNoTracking()
            .Where(s => ids.Contains(s.PlayerId) && s.CompletedAtUtc != null && s.CompletedAtUtc >= sinceUtc)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Deletes in small batches through the change tracker (sessions own their questions, so a set-based
    /// ExecuteDelete would not cascade on every provider). Each batch is committed on its own to keep
    /// transactions short; the method is idempotent and safe to re-run after a crash.
    /// </summary>
    public async Task<int> DeleteOlderThanAsync(DateTime completedBeforeUtc, DateTime abandonedBeforeUtc, CancellationToken ct)
    {
        var total = 0;
        while (true)
        {
            var batch = await db.ChallengeSessions
                .Where(s => (s.CompletedAtUtc != null && s.CompletedAtUtc < completedBeforeUtc)
                         || (s.CompletedAtUtc == null && s.CreatedAtUtc < abandonedBeforeUtc))
                .OrderBy(s => s.CreatedAtUtc)
                .Take(DeleteBatchSize)
                .ToListAsync(ct);
            if (batch.Count == 0) return total;

            db.ChallengeSessions.RemoveRange(batch);
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
            total += batch.Count;
            if (batch.Count < DeleteBatchSize) return total;
        }
    }

    public void Add(ChallengeSession session) => db.ChallengeSessions.Add(session);
}

internal sealed class ClassroomRepository(EduQuestDbContext db) : IClassroomRepository
{
    public Task<Classroom?> GetAsync(Guid id, CancellationToken ct) =>
        db.Classrooms.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Classroom>> ListByOwnerAsync(Guid ownerAccountId, CancellationToken ct) =>
        await db.Classrooms.AsNoTracking()
            .Where(c => c.OwnerAccountId == ownerAccountId)
            .OrderBy(c => c.CreatedAtUtc)
            .ToListAsync(ct);

    public void Add(Classroom classroom) => db.Classrooms.Add(classroom);

    public void Remove(Classroom classroom) => db.Classrooms.Remove(classroom);
}

internal sealed class CustomQuestionRepository(EduQuestDbContext db) : ICustomQuestionRepository
{
    public Task<CustomQuestion?> GetAsync(Guid id, CancellationToken ct) =>
        db.CustomQuestions.FirstOrDefaultAsync(q => q.Id == id, ct);

    public async Task<(IReadOnlyList<CustomQuestion> Items, int Total)> SearchAsync(QuestionQuery query, CancellationToken ct)
    {
        var q = db.CustomQuestions.AsNoTracking().AsQueryable();
        if (query.Subject is { } subject) q = q.Where(x => x.Subject == subject);
        if (query.Language is { } language) q = q.Where(x => x.Language == language);
        if (query.Active is { } active) q = q.Where(x => x.IsActive == active);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(x => x.Prompt.Contains(term) || x.CorrectAnswer.Contains(term) || x.SkillCode.Contains(term));
        }

        var total = await q.CountAsync(ct);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var page = Math.Max(1, query.Page);
        var items = await q.OrderByDescending(x => x.UpdatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task<IReadOnlyList<CustomQuestion>> ListActiveAsync(
        IReadOnlyCollection<Subject> subjects, GameLanguage language, CancellationToken ct)
    {
        var list = subjects.ToList();
        return await db.CustomQuestions.AsNoTracking()
            .Where(x => x.IsActive && x.Language == language && list.Contains(x.Subject))
            .Take(200)
            .ToListAsync(ct);
    }

    public void Add(CustomQuestion question) => db.CustomQuestions.Add(question);

    public void Remove(CustomQuestion question) => db.CustomQuestions.Remove(question);
}
