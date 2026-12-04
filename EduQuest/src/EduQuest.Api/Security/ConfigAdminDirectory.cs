using EduQuest.Application.Abstractions;

namespace EduQuest.Api.Security;

/// <summary>Administrators are listed in configuration (Admin:Emails); nobody can grant themselves the role.</summary>
public sealed class ConfigAdminDirectory(IConfiguration configuration) : IAdminDirectory
{
    private readonly HashSet<string> _emails = new(
        (configuration.GetSection("Admin:Emails").Get<string[]>() ?? [])
            .Select(e => e.Trim().ToLowerInvariant())
            .Where(e => e.Length > 0),
        StringComparer.Ordinal);

    public bool IsAdmin(string normalizedEmail) => _emails.Contains(normalizedEmail);
}
