using EduQuest.Application.Abstractions;
using EduQuest.Application.Common;
using EduQuest.Application.Mapping;
using EduQuest.Contracts;
using EduQuest.Domain.Common;
using EduQuest.Domain.Entities;
using EduQuest.Domain.Enums;
using EduQuest.Domain.Rules;

namespace EduQuest.Application.Services;

public interface IClassroomService
{
    Task<IReadOnlyList<ClassroomSummaryDto>> ListAsync(Guid teacherId, CancellationToken ct);
    Task<ClassroomSummaryDto> CreateAsync(Guid teacherId, CreateClassroomRequest request, CancellationToken ct);
    Task DeleteAsync(Guid teacherId, Guid classroomId, CancellationToken ct);
    Task<IReadOnlyList<PlayerSummaryDto>> ListStudentsAsync(Guid teacherId, Guid classroomId, CancellationToken ct);
    Task<IReadOnlyList<PlayerSummaryDto>> AddStudentsAsync(Guid teacherId, Guid classroomId, AddStudentsRequest request, CancellationToken ct);
    Task RemoveStudentAsync(Guid teacherId, Guid classroomId, Guid playerId, CancellationToken ct);
    Task<AssignmentDto> AddAssignmentAsync(Guid teacherId, Guid classroomId, CreateAssignmentRequest request, CancellationToken ct);
    Task RemoveAssignmentAsync(Guid teacherId, Guid classroomId, Guid assignmentId, CancellationToken ct);
    Task<ClassReportDto> GetReportAsync(Guid teacherId, Guid classroomId, CancellationToken ct);
}

/// <summary>
/// Teacher mode: a classroom groups student profiles owned by the teacher (no child e-mail, no child password).
/// Students play on the class devices from the teacher's session, like siblings on a family account.
/// </summary>
public sealed class ClassroomService(
    IAccountRepository accounts,
    IClassroomRepository classrooms,
    IPlayerRepository players,
    IChallengeSessionRepository sessions,
    IUnitOfWork uow,
    IClock clock) : IClassroomService
{
    private static readonly string[] StudentColors = ["#FF8FB1", "#FFB347", "#4FC3F7", "#81C784", "#BA68C8", "#FFD54F", "#F06292", "#4DB6AC"];

    public async Task<IReadOnlyList<ClassroomSummaryDto>> ListAsync(Guid teacherId, CancellationToken ct)
    {
        await EnsureTeacherAsync(teacherId, ct);
        var result = new List<ClassroomSummaryDto>();
        foreach (var classroom in await classrooms.ListByOwnerAsync(teacherId, ct))
        {
            var students = await players.ListByClassroomAsync(classroom.Id, ct);
            result.Add(Summary(classroom, students.Count));
        }
        return result;
    }

    public async Task<ClassroomSummaryDto> CreateAsync(Guid teacherId, CreateClassroomRequest request, CancellationToken ct)
    {
        await EnsureTeacherAsync(teacherId, ct);
        if ((await classrooms.ListByOwnerAsync(teacherId, ct)).Count >= Account.MaxClassrooms)
            throw new DomainException(DomainErrors.TooManyClassrooms, $"A teacher can have up to {Account.MaxClassrooms} classrooms.");

        var classroom = Classroom.Create(teacherId, request.Name, request.Grade, clock.UtcNow);
        classrooms.Add(classroom);
        await uow.SaveChangesAsync(ct);
        return Summary(classroom, 0);
    }

    public async Task DeleteAsync(Guid teacherId, Guid classroomId, CancellationToken ct)
    {
        var classroom = await LoadOwnedAsync(teacherId, classroomId, ct);
        foreach (var student in await players.ListByClassroomAsync(classroom.Id, ct)) players.Remove(student);
        classrooms.Remove(classroom);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PlayerSummaryDto>> ListStudentsAsync(Guid teacherId, Guid classroomId, CancellationToken ct)
    {
        var classroom = await LoadOwnedAsync(teacherId, classroomId, ct);
        return (await players.ListByClassroomAsync(classroom.Id, ct)).OrderBy(p => p.DisplayName).Select(p => p.ToSummary()).ToList();
    }

    public async Task<IReadOnlyList<PlayerSummaryDto>> AddStudentsAsync(Guid teacherId, Guid classroomId, AddStudentsRequest request, CancellationToken ct)
    {
        var classroom = await LoadOwnedAsync(teacherId, classroomId, ct);
        var account = await accounts.GetByIdAsync(teacherId, ct) ?? throw new NotFoundException("account");

        var names = (request.Names ?? []).Select(n => (n ?? string.Empty).Trim()).Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count == 0) throw ValidationException.For("names", "Give at least one first name.");

        var existing = await players.ListByClassroomAsync(classroom.Id, ct);
        if (existing.Count + names.Count > Classroom.MaxStudents)
            throw new DomainException(DomainErrors.TooManyProfiles, $"A classroom can have up to {Classroom.MaxStudents} students.");
        if (await players.CountByOwnerAsync(teacherId, ct) + names.Count > account.MaxProfiles)
            throw new DomainException(DomainErrors.TooManyProfiles, $"This account can have up to {account.MaxProfiles} profiles.");

        var created = new List<Player>();
        for (var i = 0; i < names.Count; i++)
        {
            var student = Player.Create(teacherId, names[i], request.Age, request.Language.ToDomain(),
                StudentColors[(existing.Count + i) % StudentColors.Length], clock.UtcNow);
            student.AssignToClassroom(classroom.Id);
            players.Add(student);
            created.Add(student);
        }
        await uow.SaveChangesAsync(ct);
        return created.Select(p => p.ToSummary()).ToList();
    }

    public async Task RemoveStudentAsync(Guid teacherId, Guid classroomId, Guid playerId, CancellationToken ct)
    {
        var classroom = await LoadOwnedAsync(teacherId, classroomId, ct);
        var student = await players.GetAsync(playerId, ct);
        if (student is null || student.ClassroomId != classroom.Id) throw new NotFoundException("player");
        players.Remove(student);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<AssignmentDto> AddAssignmentAsync(Guid teacherId, Guid classroomId, CreateAssignmentRequest request, CancellationToken ct)
    {
        var classroom = await LoadOwnedAsync(teacherId, classroomId, ct);
        var assignment = classroom.AddAssignment(request.Title, request.Subject.ToDomain(), request.TargetChallenges, request.DueDate, clock.UtcNow);
        await uow.SaveChangesAsync(ct);
        var students = await players.ListByClassroomAsync(classroom.Id, ct);
        return new AssignmentDto(assignment.Id, assignment.Title, assignment.Subject.ToContract(), assignment.TargetChallenges,
            assignment.DueDate, 0, students.Count);
    }

    public async Task RemoveAssignmentAsync(Guid teacherId, Guid classroomId, Guid assignmentId, CancellationToken ct)
    {
        var classroom = await LoadOwnedAsync(teacherId, classroomId, ct);
        classroom.RemoveAssignment(assignmentId);
        await uow.SaveChangesAsync(ct);
    }

    /// <summary>One screen for the teacher: who progresses, who struggles, which skills to re-teach, homework status.</summary>
    public async Task<ClassReportDto> GetReportAsync(Guid teacherId, Guid classroomId, CancellationToken ct)
    {
        var classroom = await LoadOwnedAsync(teacherId, classroomId, ct);
        var students = (await players.ListByClassroomAsync(classroom.Id, ct)).OrderBy(p => p.DisplayName).ToList();
        var since = clock.UtcNow.AddDays(-90);
        var activeAssignments = classroom.Assignments.Where(a => a.DueDate >= clock.Today.AddDays(-30)).OrderBy(a => a.DueDate).ToList();
        if (activeAssignments.Count > 0) since = new[] { since, activeAssignments.Min(a => a.CreatedAtUtc) }.Min();

        var completed = students.Count == 0
            ? []
            : await sessions.ListCompletedSinceAsync(students.Select(s => s.Id).ToList(), since, ct);

        var reports = students.Select(student =>
        {
            var own = completed.Where(s => s.PlayerId == student.Id).ToList();
            var weakSkills = student.SkillStats()
                .Where(s => s.Attempts >= 3 && s.Mastery < MasteryRules.StrugglingThreshold)
                .Take(3).Select(s => $"{s.Emoji} {s.Name}").ToList();
            return new StudentReportDto(
                student.Id, student.DisplayName, student.Age, student.Level, student.TotalStars,
                LearningAnalytics.Percent(student.CorrectAnswers, student.TotalAnswers), student.SessionsCompleted,
                own.Max(s => s.CompletedAtUtc),
                LearningAnalytics.SubjectStats(student, own),
                activeAssignments.Select(a => new StudentAssignmentDto(a.Id,
                    Math.Min(AssignmentProgress.CountDone(a, student.Id, own), a.TargetChallenges), a.TargetChallenges)).ToList(),
                weakSkills);
        }).ToList();

        var assignments = activeAssignments.Select(a => new AssignmentDto(a.Id, a.Title, a.Subject.ToContract(), a.TargetChallenges, a.DueDate,
            students.Count(s => AssignmentProgress.CountDone(a, s.Id, completed) >= a.TargetChallenges), students.Count)).ToList();

        return new ClassReportDto(Summary(classroom, students.Count), reports, assignments);
    }

    private ClassroomSummaryDto Summary(Classroom classroom, int studentCount) =>
        new(classroom.Id, classroom.Name, classroom.Grade, studentCount, classroom.ActiveAssignments(clock.Today).Count);

    private async Task EnsureTeacherAsync(Guid accountId, CancellationToken ct)
    {
        var account = await accounts.GetByIdAsync(accountId, ct) ?? throw new NotFoundException("account");
        if (account.Role is not (AccountRole.Teacher or AccountRole.Admin))
            throw new ForbiddenException("Only teacher accounts can manage classrooms.");
    }

    private async Task<Classroom> LoadOwnedAsync(Guid teacherId, Guid classroomId, CancellationToken ct)
    {
        await EnsureTeacherAsync(teacherId, ct);
        var classroom = await classrooms.GetAsync(classroomId, ct);
        if (classroom is null || classroom.OwnerAccountId != teacherId) throw new NotFoundException("classroom");
        return classroom;
    }
}
