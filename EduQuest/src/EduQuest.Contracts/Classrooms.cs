namespace EduQuest.Contracts;

public sealed record ClassroomSummaryDto(Guid Id, string Name, string Grade, int StudentCount, int ActiveAssignments);

public sealed record CreateClassroomRequest(string Name, string Grade);

/// <summary>Creates several student profiles at once (first names only, no personal data).</summary>
public sealed record AddStudentsRequest(IReadOnlyList<string> Names, int Age, Lang Language);

public sealed record CreateAssignmentRequest(string Title, SubjectKind Subject, int TargetChallenges, DateOnly DueDate);

public sealed record AssignmentDto(Guid Id, string Title, SubjectKind Subject, int TargetChallenges, DateOnly DueDate,
    int CompletedStudents, int TotalStudents);

public sealed record StudentAssignmentDto(Guid AssignmentId, int Done, int Target);

public sealed record StudentReportDto(
    Guid PlayerId,
    string Name,
    int Age,
    int Level,
    int TotalStars,
    int AccuracyPercent,
    int SessionsCompleted,
    DateTime? LastActiveUtc,
    IReadOnlyList<SubjectStatDto> Subjects,
    IReadOnlyList<StudentAssignmentDto> Assignments,
    IReadOnlyList<string> SkillsToWork);

public sealed record ClassReportDto(ClassroomSummaryDto Classroom, IReadOnlyList<StudentReportDto> Students, IReadOnlyList<AssignmentDto> Assignments);
