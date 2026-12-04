using EduQuest.Application.Abstractions;
using EduQuest.Application.Challenges;
using EduQuest.Application.Common;
using EduQuest.Application.Mapping;
using EduQuest.Application.Telemetry;
using EduQuest.Contracts;
using EduQuest.Domain.Catalog;
using EduQuest.Domain.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using EduQuest.Domain.Rules;

namespace EduQuest.Application.Services;

public interface IChallengeService
{
    Task<ChallengeDto> StartAsync(Guid accountId, Guid playerId, StartChallengeRequest request, CancellationToken ct);
    Task<AnswerResultDto> AnswerAsync(Guid accountId, Guid playerId, Guid sessionId, AnswerRequest request, CancellationToken ct);
    Task<ChallengeResultDto> CompleteAsync(Guid accountId, Guid playerId, Guid sessionId, CancellationToken ct);
}

public sealed class ChallengeService(
    IPlayerRepository players,
    IChallengeSessionRepository sessions,
    ICustomQuestionRepository questionBank,
    ChallengeFactory factory,
    IAccountNotifier notifier,
    IUnitOfWork uow,
    IClock clock) : IChallengeService
{
    private static readonly Subject[] AllSubjects = [Subject.Math, Subject.Language, Subject.Logic, Subject.Science];

    public async Task<ChallengeDto> StartAsync(Guid accountId, Guid playerId, StartChallengeRequest request, CancellationToken ct)
    {
        using var activity = EduQuestTelemetry.Start("challenge.start");
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        if (player.IsPlaytimeExceeded(clock.Today))
            throw new DomainException(DomainErrors.PlaytimeExceeded, "Daily playtime limit reached. See you tomorrow!");

        var zone = WorldCatalog.Find(request.ZoneCode) ?? throw new NotFoundException("zone");
        player.EnsureCanPlay(zone, request.StationIndex);

        var subjects = zone.Subject == Subject.Mixed ? AllSubjects : [zone.Subject];
        var bank = await questionBank.ListActiveAsync(subjects, player.Language, ct);

        var session = factory.Create(player, zone, request.StationIndex, clock.UtcNow, bank);
        sessions.Add(session);
        await uow.SaveChangesAsync(ct);

        EduQuestTelemetry.ChallengesStarted.Add(1, EduQuestTelemetry.Tag("subject", zone.Subject.ToString()));
        activity?.SetTag("challenge.zone", zone.Code);
        activity?.SetTag("challenge.difficulty", session.Difficulty);

        return new ChallengeDto(session.Id, zone.Code, zone.Name.Get(player.Language), session.StationIndex,
            session.Subject.ToContract(), session.Difficulty, AgePolicy.ShouldReadAloud(session.Difficulty),
            session.Questions.Select(q => q.ToDto(player.Language)).ToList());
    }

    public async Task<AnswerResultDto> AnswerAsync(Guid accountId, Guid playerId, Guid sessionId, AnswerRequest request, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var session = await LoadSessionAsync(playerId, sessionId, ct);

        var question = session.Answer(request.QuestionIndex, request.AnswerIndex, clock.UtcNow);
        var correct = question.IsCorrect == true;

        // Knowledge tracing: the difficulty of a review question is the one it was generated at.
        player.RecordAnswer(question.SkillCode, question.Subject, session.Difficulty, correct, question.IsReview, clock.UtcNow);
        await uow.SaveChangesAsync(ct);

        EduQuestTelemetry.Answers.Add(1, EduQuestTelemetry.Tag("subject", question.Subject.ToString()), EduQuestTelemetry.Tag("correct", correct), EduQuestTelemetry.Tag("review", question.IsReview));
        return new AnswerResultDto(correct, question.CorrectIndex, question.Explanation);
    }

    public async Task<ChallengeResultDto> CompleteAsync(Guid accountId, Guid playerId, Guid sessionId, CancellationToken ct)
    {
        using var activity = EduQuestTelemetry.Start("challenge.complete");
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var session = await LoadSessionAsync(playerId, sessionId, ct);
        var zone = WorldCatalog.Find(session.ZoneCode) ?? throw new NotFoundException("zone");

        var (correct, total) = session.Complete(clock.UtcNow);
        var outcome = player.CompleteChallenge(zone, session.StationIndex, session.Subject, correct, total, session.Difficulty, clock.UtcNow);
        await uow.SaveChangesAsync(ct);

        EduQuestTelemetry.ChallengesCompleted.Add(1, EduQuestTelemetry.Tag("subject", session.Subject.ToString()), EduQuestTelemetry.Tag("stars", outcome.Stars));
        EduQuestTelemetry.ChallengeAccuracy.Record(total == 0 ? 0 : 100.0 * correct / total, EduQuestTelemetry.Tag("subject", session.Subject.ToString()));
        EduQuestTelemetry.CoinsEarned.Add(outcome.CoinsEarned + outcome.BonusCoins);

        await PublishLiveEventsAsync(accountId, player, zone, outcome, ct);

        return new ChallengeResultDto(
            outcome.Correct, outcome.Total, outcome.Stars, outcome.CoinsEarned, outcome.BonusCoins, outcome.XpEarned,
            outcome.LeveledUp, outcome.NewLevel, player.Coins, outcome.NextDifficulty,
            outcome.NewAchievements.ToDtos(player),
            outcome.NewlyUnlockedZones.Select(z => z.Name.Get(player.Language)).ToList(),
            outcome.DailyQuestCompleted,
            outcome.KeyEarned,
            player.KeysEarned);
    }

    /// <summary>Parents and teachers see progress as it happens (SignalR); failures never break the game.</summary>
    private async Task PublishLiveEventsAsync(Guid accountId, Player player, ZoneDefinition zone, SessionOutcome outcome, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var zoneName = zone.Name.Get(player.Language);
        var events = new List<LiveEventDto>
        {
            new(LiveEventKinds.ChallengeCompleted, player.Id, player.DisplayName, zoneName, outcome.Stars, outcome.Correct, outcome.Total, null, now)
        };
        if (outcome.KeyEarned)
            events.Add(new(LiveEventKinds.KeyEarned, player.Id, player.DisplayName, zoneName, 0, 0, 0, player.KeysEarned.ToString(), now));
        if (outcome.LeveledUp)
            events.Add(new(LiveEventKinds.LevelUp, player.Id, player.DisplayName, null, 0, 0, 0, outcome.NewLevel.ToString(), now));
        if (outcome.DailyQuestCompleted)
            events.Add(new(LiveEventKinds.QuestCompleted, player.Id, player.DisplayName, null, 0, 0, 0, null, now));
        events.AddRange(outcome.NewAchievements.Select(a =>
            new LiveEventDto(LiveEventKinds.Achievement, player.Id, player.DisplayName, null, 0, 0, 0, $"{a.Emoji} {a.Name.Get(player.Language)}", now)));

        foreach (var liveEvent in events)
        {
            try { await notifier.NotifyAsync(accountId, liveEvent, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException) { /* best effort: the game must never fail because of a push */ }
        }
    }

    private async Task<ChallengeSession> LoadSessionAsync(Guid playerId, Guid sessionId, CancellationToken ct)
    {
        var session = await sessions.GetAsync(sessionId, ct);
        if (session is null || session.PlayerId != playerId) throw new NotFoundException("challenge");
        return session;
    }
}
