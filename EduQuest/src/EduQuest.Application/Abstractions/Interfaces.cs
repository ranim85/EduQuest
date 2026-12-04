using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;

namespace EduQuest.Application.Abstractions;

// Ports implemented by the Infrastructure / Api layers (Dependency Inversion Principle).

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Account?> GetByEmailAsync(string normalizedEmail, CancellationToken ct);
    void Add(Account account);
    void Remove(Account account);
}

public interface IPlayerRepository
{
    Task<Player?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Player>> ListByOwnerAsync(Guid ownerAccountId, CancellationToken ct);
    Task<IReadOnlyList<Player>> ListByClassroomAsync(Guid classroomId, CancellationToken ct);
    Task<int> CountByOwnerAsync(Guid ownerAccountId, CancellationToken ct);
    void Add(Player player);
    void Remove(Player player);
}

public interface IChallengeSessionRepository
{
    Task<ChallengeSession?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ChallengeSession>> ListCompletedAsync(Guid playerId, int take, CancellationToken ct);
    /// <summary>Completed sessions of several players since a date (classroom reports, homework progress).</summary>
    Task<IReadOnlyList<ChallengeSession>> ListCompletedSinceAsync(IReadOnlyCollection<Guid> playerIds, DateTime sinceUtc, CancellationToken ct);
    /// <summary>Data retention: deletes completed sessions before a date and abandoned ones before another.</summary>
    Task<int> DeleteOlderThanAsync(DateTime completedBeforeUtc, DateTime abandonedBeforeUtc, CancellationToken ct);
    void Add(ChallengeSession session);
}

public interface IClassroomRepository
{
    Task<Classroom?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Classroom>> ListByOwnerAsync(Guid ownerAccountId, CancellationToken ct);
    void Add(Classroom classroom);
    void Remove(Classroom classroom);
}

public sealed record QuestionQuery(Subject? Subject, GameLanguage? Language, string? Search, bool? Active, int Page, int PageSize);

public interface ICustomQuestionRepository
{
    Task<CustomQuestion?> GetAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<CustomQuestion> Items, int Total)> SearchAsync(QuestionQuery query, CancellationToken ct);
    /// <summary>Active questions usable for a challenge (small result: filtered by subjects and language).</summary>
    Task<IReadOnlyList<CustomQuestion>> ListActiveAsync(IReadOnlyCollection<Subject> subjects, GameLanguage language, CancellationToken ct);
    void Add(CustomQuestion question);
    void Remove(CustomQuestion question);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public sealed record IssuedToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    IssuedToken Issue(Account account);
}

/// <summary>Who is an administrator (configuration-driven, never self-assigned).</summary>
public interface IAdminDirectory
{
    bool IsAdmin(string normalizedEmail);
}

public interface IClock
{
    DateTime UtcNow { get; }
    DateOnly Today => DateOnly.FromDateTime(UtcNow);
}

/// <summary>Randomness behind an interface so question generation is deterministic in tests.</summary>
public interface IRandomSource
{
    int Next(int minInclusive, int maxExclusive);
}

/// <summary>Everything a hint provider may know about a question. The child's identity is never included.</summary>
public sealed record HintContext(
    Subject Subject,
    string SkillCode,
    string Prompt,
    string? Visual,
    IReadOnlyList<string> Options,
    string CorrectAnswer,
    int Age,
    GameLanguage Language);

/// <summary>
/// A source of hints. Implementations are tried in order (an AI model first when configured, the offline
/// templates last); each answer goes through the safety policy before reaching a child.
/// </summary>
public interface IHintProvider
{
    string Name { get; }
    int Order { get; }
    Task<string?> GetHintAsync(HintContext context, CancellationToken ct);
}

/// <summary>Real-time push to the adults of an account (parent dashboard, teacher board).</summary>
public interface IAccountNotifier
{
    Task NotifyAsync(Guid accountId, Contracts.LiveEventDto liveEvent, CancellationToken ct);
}
