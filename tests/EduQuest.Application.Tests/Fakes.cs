using EduQuest.Application.Abstractions;
using EduQuest.Application.Challenges;
using EduQuest.Application.Challenges.Generators;
using EduQuest.Application.Common;
using EduQuest.Application.Hints;
using EduQuest.Application.QuestionBank;
using EduQuest.Application.Services;
using EduQuest.Contracts;
using EduQuest.Domain.Entities;

namespace EduQuest.Application.Tests;

// In-memory implementations of the infrastructure ports: services are tested without a database.

internal sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 11, 30, 9, 0, 0, DateTimeKind.Utc);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int Saves { get; private set; }
    public Task SaveChangesAsync(CancellationToken ct) { Saves++; return Task.CompletedTask; }
}

internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hashed::{password}";
    public bool Verify(string password, string hash) => hash == $"hashed::{password}";
}

internal sealed class FakeTokenService(IClock clock) : ITokenService
{
    public IssuedToken Issue(Account account) => new($"token-for-{account.Id}", clock.UtcNow.AddDays(7));
}

internal sealed class InMemoryAccounts : IAccountRepository
{
    public List<Account> Items { get; } = [];
    public Task<Account?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.FirstOrDefault(a => a.Id == id));
    public Task<Account?> GetByEmailAsync(string email, CancellationToken ct) => Task.FromResult(Items.FirstOrDefault(a => a.Email == email));
    public void Add(Account account) => Items.Add(account);
    public void Remove(Account account) => Items.Remove(account);
}

internal sealed class InMemoryPlayers : IPlayerRepository
{
    public List<Player> Items { get; } = [];
    public Task<Player?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.FirstOrDefault(p => p.Id == id));
    public Task<IReadOnlyList<Player>> ListByOwnerAsync(Guid accountId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Player>>(Items.Where(p => p.OwnerAccountId == accountId).ToList());
    public Task<IReadOnlyList<Player>> ListByClassroomAsync(Guid classroomId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Player>>(Items.Where(p => p.ClassroomId == classroomId).ToList());
    public Task<int> CountByOwnerAsync(Guid accountId, CancellationToken ct) => Task.FromResult(Items.Count(p => p.OwnerAccountId == accountId));
    public void Add(Player player) => Items.Add(player);
    public void Remove(Player player) => Items.Remove(player);
}

internal sealed class InMemorySessions : IChallengeSessionRepository
{
    public List<ChallengeSession> Items { get; } = [];
    public Task<ChallengeSession?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.FirstOrDefault(s => s.Id == id));
    public Task<IReadOnlyList<ChallengeSession>> ListCompletedAsync(Guid playerId, int take, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ChallengeSession>>(Items.Where(s => s.PlayerId == playerId && s.IsCompleted)
            .OrderByDescending(s => s.CompletedAtUtc).Take(take).ToList());
    public Task<IReadOnlyList<ChallengeSession>> ListCompletedSinceAsync(IReadOnlyCollection<Guid> playerIds, DateTime sinceUtc, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ChallengeSession>>(Items.Where(s => playerIds.Contains(s.PlayerId) && s.CompletedAtUtc >= sinceUtc).ToList());
    public Task<int> DeleteOlderThanAsync(DateTime completedBeforeUtc, DateTime abandonedBeforeUtc, CancellationToken ct) =>
        Task.FromResult(Items.RemoveAll(s => s.CompletedAtUtc < completedBeforeUtc || (!s.IsCompleted && s.CreatedAtUtc < abandonedBeforeUtc)));
    public void Add(ChallengeSession session) => Items.Add(session);
}

internal sealed class InMemoryClassrooms : IClassroomRepository
{
    public List<Classroom> Items { get; } = [];
    public Task<Classroom?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.FirstOrDefault(c => c.Id == id));
    public Task<IReadOnlyList<Classroom>> ListByOwnerAsync(Guid ownerAccountId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Classroom>>(Items.Where(c => c.OwnerAccountId == ownerAccountId).ToList());
    public void Add(Classroom classroom) => Items.Add(classroom);
    public void Remove(Classroom classroom) => Items.Remove(classroom);
}

internal sealed class InMemoryQuestions : ICustomQuestionRepository
{
    public List<CustomQuestion> Items { get; } = [];
    public Task<CustomQuestion?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.FirstOrDefault(q => q.Id == id));
    public Task<(IReadOnlyList<CustomQuestion> Items, int Total)> SearchAsync(QuestionQuery query, CancellationToken ct)
    {
        var filtered = Items.Where(q => (query.Subject is null || q.Subject == query.Subject)
                                         && (query.Language is null || q.Language == query.Language)
                                         && (query.Active is null || q.IsActive == query.Active)
                                         && (query.Search is null || q.Prompt.Contains(query.Search, StringComparison.OrdinalIgnoreCase))).ToList();
        return Task.FromResult<(IReadOnlyList<CustomQuestion>, int)>((filtered.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList(), filtered.Count));
    }
    public Task<IReadOnlyList<CustomQuestion>> ListActiveAsync(IReadOnlyCollection<Domain.Enums.Subject> subjects, Domain.Enums.GameLanguage language, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CustomQuestion>>(Items.Where(q => q.IsActive && subjects.Contains(q.Subject) && q.Language == language).ToList());
    public void Add(CustomQuestion question) => Items.Add(question);
    public void Remove(CustomQuestion question) => Items.Remove(question);
}

internal sealed class FakeNotifier : IAccountNotifier
{
    public List<(Guid AccountId, LiveEventDto Event)> Sent { get; } = [];
    public Task NotifyAsync(Guid accountId, LiveEventDto liveEvent, CancellationToken ct)
    {
        Sent.Add((accountId, liveEvent));
        return Task.CompletedTask;
    }
}

internal sealed class FakeAdminDirectory(params string[] admins) : IAdminDirectory
{
    public bool IsAdmin(string normalizedEmail) => admins.Contains(normalizedEmail);
}

/// <summary>A hint provider returning a fixed text (simulates an AI model, good or bad).</summary>
internal sealed class StubHintProvider(string? text, bool fail = false) : IHintProvider
{
    public string Name => "ai";
    public int Order => 0;
    public int Calls { get; private set; }
    public Task<string?> GetHintAsync(HintContext context, CancellationToken ct)
    {
        Calls++;
        if (fail) throw new HttpRequestException("model unavailable");
        return Task.FromResult(text);
    }
}

/// <summary>Wires every service with fakes, like the real composition root does with EF Core.</summary>
internal sealed class TestApp
{
    public FakeClock Clock { get; } = new();
    public FakeUnitOfWork Uow { get; } = new();
    public InMemoryAccounts Parents { get; } = new();
    public InMemoryClassrooms Classrooms { get; } = new();
    public InMemoryQuestions Questions { get; } = new();
    public FakeNotifier Notifier { get; } = new();
    public FakeAdminDirectory Admins { get; set; } = new("admin@eduquest.local");
    public List<IHintProvider> HintProviders { get; } = [new TemplateHintProvider()];
    public InMemoryPlayers Players { get; } = new();
    public InMemorySessions Sessions { get; } = new();
    public ChallengeFactory Factory { get; }

    public TestApp(int seed = 1234)
    {
        Factory = new ChallengeFactory(
            [new MathQuestionGenerator(), new LanguageQuestionGenerator(), new LogicQuestionGenerator(), new ScienceQuestionGenerator()],
            new SeededRandomSource(seed));
    }

    public AuthService Auth => new(Parents, new FakePasswordHasher(), new FakeTokenService(Clock), Uow, Clock, Admins);
    public PlayerService PlayerService => new(Players, Parents, Classrooms, Sessions, Notifier, Uow, Clock);
    public ChallengeService Challenges => new(Players, Sessions, Questions, Factory, Notifier, Uow, Clock);
    public HintService Hints => new(Players, Sessions, HintProviders, Uow, Clock);
    public ClassroomService ClassroomService => new(Parents, Classrooms, Players, Sessions, Uow, Clock);
    public QuestionBankService Bank => new(Parents, Questions, Uow, Clock);
    public PrivacyService Privacy => new(Parents, Players, Classrooms, Sessions, new FakePasswordHasher(), Uow, Clock);
    public ShopService Shop => new(Players, Uow, Clock);
    public StatsService Stats => new(Players, Sessions, Clock);

    /// <summary>Creates an account directly (parent by default) and returns its id.</summary>
    public Guid NewAccount(Domain.Enums.AccountRole role = Domain.Enums.AccountRole.Parent, string? email = null)
    {
        var account = Account.Create(email ?? $"{Guid.NewGuid():N}@test.local", "Famille Test", "hashed::secret123", Clock.UtcNow, role);
        Parents.Add(account);
        return account.Id;
    }

    public static IEnumerable<IQuestionGenerator> AllGenerators() =>
        [new MathQuestionGenerator(), new LanguageQuestionGenerator(), new LogicQuestionGenerator(), new ScienceQuestionGenerator()];
}
