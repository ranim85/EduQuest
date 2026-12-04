using EduQuest.Application.Abstractions;
using EduQuest.Application.Mapping;
using EduQuest.Contracts;
using EduQuest.Domain.Entities;

namespace EduQuest.Application.Services;

/// <summary>Homework progress, computed from completed challenges (single source of truth for students and teachers).</summary>
public static class AssignmentProgress
{
    public static int CountDone(Assignment assignment, Guid playerId, IEnumerable<ChallengeSession> completed) =>
        completed.Count(s => s.PlayerId == playerId && s.CompletedAtUtc is { } at && assignment.Counts(s.Subject, at));

    public static async Task<IReadOnlyList<AssignmentProgressDto>> ForPlayerAsync(Player player,
        IClassroomRepository classrooms, IChallengeSessionRepository sessions, DateOnly today, CancellationToken ct)
    {
        if (player.ClassroomId is not { } classroomId) return [];
        var classroom = await classrooms.GetAsync(classroomId, ct);
        if (classroom is null) return [];

        var active = classroom.ActiveAssignments(today);
        if (active.Count == 0) return [];

        var since = active.Min(a => a.CreatedAtUtc);
        var completed = await sessions.ListCompletedSinceAsync([player.Id], since, ct);
        return active
            .Select(a => new AssignmentProgressDto(a.Id, a.Title, a.Subject.ToContract(),
                Math.Min(CountDone(a, player.Id, completed), a.TargetChallenges), a.TargetChallenges, a.DueDate))
            .ToList();
    }
}
