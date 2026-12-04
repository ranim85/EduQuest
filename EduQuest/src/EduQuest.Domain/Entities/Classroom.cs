using EduQuest.Domain.Common;
using EduQuest.Domain.Enums;

namespace EduQuest.Domain.Entities;

/// <summary>A teacher's class. Students are ordinary Player profiles linked by <see cref="Player.ClassroomId"/>.</summary>
public sealed class Classroom : Entity
{
    private readonly List<Assignment> _assignments = [];

    private Classroom() { } // EF Core

    public Guid OwnerAccountId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Grade { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public IReadOnlyCollection<Assignment> Assignments => _assignments.AsReadOnly();

    public const int MaxStudents = 35;
    public const int MaxActiveAssignments = 20;

    public static Classroom Create(Guid ownerAccountId, string name, string grade, DateTime nowUtc)
    {
        var classroom = new Classroom { OwnerAccountId = ownerAccountId, CreatedAtUtc = nowUtc };
        classroom.Rename(name, grade);
        return classroom;
    }

    public void Rename(string name, string grade)
    {
        var n = (name ?? string.Empty).Trim();
        var g = (grade ?? string.Empty).Trim();
        if (n.Length is < 2 or > 40) throw new DomainException(DomainErrors.InvalidClassroom, "Class name must contain 2 to 40 characters.");
        if (g.Length > 20) throw new DomainException(DomainErrors.InvalidClassroom, "Grade must be 20 characters or fewer.");
        Name = n;
        Grade = g;
    }

    public Assignment AddAssignment(string title, Subject subject, int targetChallenges, DateOnly dueDate, DateTime nowUtc)
    {
        if (_assignments.Count(a => a.DueDate >= DateOnly.FromDateTime(nowUtc)) >= MaxActiveAssignments)
            throw new DomainException(DomainErrors.InvalidAssignment, "Too many active assignments.");
        var assignment = new Assignment(title, subject, targetChallenges, dueDate, nowUtc);
        _assignments.Add(assignment);
        return assignment;
    }

    public void RemoveAssignment(Guid assignmentId) => _assignments.RemoveAll(a => a.Id == assignmentId);

    public IReadOnlyList<Assignment> ActiveAssignments(DateOnly today) =>
        _assignments.Where(a => a.DueDate >= today).OrderBy(a => a.DueDate).ToList();
}

/// <summary>"Finish N challenges of a subject before a date". Mixed means any subject.</summary>
public sealed class Assignment
{
    private Assignment() { } // EF Core

    internal Assignment(string title, Subject subject, int targetChallenges, DateOnly dueDate, DateTime nowUtc)
    {
        var t = (title ?? string.Empty).Trim();
        if (t.Length is < 3 or > 80) throw new DomainException(DomainErrors.InvalidAssignment, "Title must contain 3 to 80 characters.");
        if (targetChallenges is < 1 or > 30) throw new DomainException(DomainErrors.InvalidAssignment, "Target must be between 1 and 30 challenges.");
        if (dueDate < DateOnly.FromDateTime(nowUtc)) throw new DomainException(DomainErrors.InvalidAssignment, "The due date is in the past.");
        if (!Enum.IsDefined(subject)) throw new DomainException(DomainErrors.InvalidAssignment, "Unknown subject.");

        Id = Guid.NewGuid();
        Title = t;
        Subject = subject;
        TargetChallenges = targetChallenges;
        DueDate = dueDate;
        CreatedAtUtc = nowUtc;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public Subject Subject { get; private set; }
    public int TargetChallenges { get; private set; }
    public DateOnly DueDate { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Does a completed challenge count towards this assignment?</summary>
    public bool Counts(Subject challengeSubject, DateTime completedAtUtc) =>
        completedAtUtc >= CreatedAtUtc
        && DateOnly.FromDateTime(completedAtUtc) <= DueDate
        && (Subject == Subject.Mixed || Subject == challengeSubject);
}
