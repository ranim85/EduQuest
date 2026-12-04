using EduQuest.Api.Security;
using EduQuest.Application.Services;
using EduQuest.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Controllers;

/// <summary>Teacher mode: classes, students, homework assignments and the class report.</summary>
[Route("api/classrooms")]
[Authorize(Policy = AppRoles.TeacherPolicy)]
public sealed class ClassroomsController(IClassroomService classrooms) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClassroomSummaryDto>>> List(CancellationToken ct) =>
        Ok(await classrooms.ListAsync(AccountId, ct));

    [HttpPost]
    public async Task<ActionResult<ClassroomSummaryDto>> Create(CreateClassroomRequest request, CancellationToken ct)
    {
        var created = await classrooms.CreateAsync(AccountId, request, ct);
        return CreatedAtAction(nameof(Report), new { classroomId = created.Id }, created);
    }

    [HttpDelete("{classroomId:guid}")]
    public async Task<IActionResult> Delete(Guid classroomId, CancellationToken ct)
    {
        await classrooms.DeleteAsync(AccountId, classroomId, ct);
        return NoContent();
    }

    [HttpGet("{classroomId:guid}/students")]
    public async Task<ActionResult<IReadOnlyList<PlayerSummaryDto>>> Students(Guid classroomId, CancellationToken ct) =>
        Ok(await classrooms.ListStudentsAsync(AccountId, classroomId, ct));

    /// <summary>Creates several student profiles at once (first names only — data minimisation).</summary>
    [HttpPost("{classroomId:guid}/students")]
    public async Task<ActionResult<IReadOnlyList<PlayerSummaryDto>>> AddStudents(Guid classroomId, AddStudentsRequest request, CancellationToken ct) =>
        Ok(await classrooms.AddStudentsAsync(AccountId, classroomId, request, ct));

    [HttpDelete("{classroomId:guid}/students/{playerId:guid}")]
    public async Task<IActionResult> RemoveStudent(Guid classroomId, Guid playerId, CancellationToken ct)
    {
        await classrooms.RemoveStudentAsync(AccountId, classroomId, playerId, ct);
        return NoContent();
    }

    [HttpPost("{classroomId:guid}/assignments")]
    public async Task<ActionResult<AssignmentDto>> AddAssignment(Guid classroomId, CreateAssignmentRequest request, CancellationToken ct) =>
        Ok(await classrooms.AddAssignmentAsync(AccountId, classroomId, request, ct));

    [HttpDelete("{classroomId:guid}/assignments/{assignmentId:guid}")]
    public async Task<IActionResult> RemoveAssignment(Guid classroomId, Guid assignmentId, CancellationToken ct)
    {
        await classrooms.RemoveAssignmentAsync(AccountId, classroomId, assignmentId, ct);
        return NoContent();
    }

    /// <summary>Per-student accuracy, struggling skills and homework progress.</summary>
    [HttpGet("{classroomId:guid}/report")]
    public async Task<ActionResult<ClassReportDto>> Report(Guid classroomId, CancellationToken ct) =>
        Ok(await classrooms.GetReportAsync(AccountId, classroomId, ct));
}
