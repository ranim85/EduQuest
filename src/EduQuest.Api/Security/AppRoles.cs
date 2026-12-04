using EduQuest.Domain.Enums;

namespace EduQuest.Api.Security;

/// <summary>
/// Role names carried in the JWT and the authorization policies built on them. Authorization is enforced twice:
/// coarse-grained here (policy on the controller) and fine-grained in the Application layer (ownership checks),
/// so a forged or stale role claim alone never grants access to someone else's data.
/// </summary>
public static class AppRoles
{
    public const string ClaimType = "role";

    public const string Parent = nameof(AccountRole.Parent);
    public const string Teacher = nameof(AccountRole.Teacher);
    public const string Admin = nameof(AccountRole.Admin);

    public const string TeacherPolicy = "teacher";
    public const string AdminPolicy = "admin";
}
