using EduQuest.Application.Abstractions;
using EduQuest.Application.Mapping;
using EduQuest.Contracts;
using EduQuest.Domain.Catalog;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using EduQuest.Domain.Rules;

namespace EduQuest.Application.Services;

public interface IStatsService
{
    Task<PlayerStatsDto> GetAsync(Guid accountId, Guid playerId, CancellationToken ct);
}

/// <summary>Analytics shared by the parent dashboard, the teacher report and the GDPR export.</summary>
public static class LearningAnalytics
{
    public static readonly Subject[] Subjects = [Subject.Math, Subject.Language, Subject.Logic, Subject.Science];

    public static int Percent(int part, int total) => total == 0 ? 0 : (int)Math.Round(100.0 * part / total);

    /// <summary>Same rule as the game score: an unanswered question of a completed challenge counts as wrong.</summary>
    public static IReadOnlyList<SubjectStatDto> SubjectStats(Player player, IReadOnlyCollection<ChallengeSession> completed)
    {
        var questions = completed.SelectMany(s => s.Questions).ToList();
        return Subjects.Select(subject =>
        {
            var ofSubject = questions.Where(q => q.Subject == subject).ToList();
            var sessionCount = completed.Count(s => s.Questions.Any(q => q.Subject == subject));
            return new SubjectStatDto(subject.ToContract(), sessionCount,
                Percent(ofSubject.Count(q => q.IsCorrect == true), ofSubject.Count), player.EffectiveDifficulty(subject));
        }).ToList();
    }

    public static IReadOnlyList<RecentSessionDto> Recent(Player player, IEnumerable<ChallengeSession> completed, int take) =>
        completed.OrderByDescending(s => s.CompletedAtUtc).Take(take).Select(s => new RecentSessionDto(
            s.CompletedAtUtc ?? s.CreatedAtUtc,
            WorldCatalog.Find(s.ZoneCode)?.Name.Get(player.Language) ?? s.ZoneCode,
            s.Subject.ToContract(), s.CorrectCount, s.Questions.Count, s.Stars)).ToList();
}

/// <summary>Learning analytics for the parent dashboard: subjects, fine-grained skills, review queue, screen time.</summary>
public sealed class StatsService(IPlayerRepository players, IChallengeSessionRepository sessions, IClock clock) : IStatsService
{
    public async Task<PlayerStatsDto> GetAsync(Guid accountId, Guid playerId, CancellationToken ct)
    {
        var player = await players.LoadOwnedAsync(accountId, playerId, ct);
        var completed = await sessions.ListCompletedAsync(playerId, 100, ct);

        return new PlayerStatsDto(
            player.Id, player.DisplayName, player.Level, player.TotalStars,
            WorldCatalog.TotalStations * ProgressionRules.StarsPerStation,
            player.SessionsCompleted, LearningAnalytics.Percent(player.CorrectAnswers, player.TotalAnswers),
            player.PlaytimeMinutes(clock.Today), player.DailyLimitMinutes, player.StreakDays,
            LearningAnalytics.SubjectStats(player, completed),
            LearningAnalytics.Recent(player, completed, 10),
            player.SkillStats(),
            player.ReviewQueue(),
            player.DueReviews(clock.Today).Count,
            completed.Sum(s => s.HintsUsed));
    }
}
