using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EduQuest.Infrastructure.Persistence;

/// <summary>
/// Used only by the <c>dotnet ef</c> tooling. Migrations are provider-specific, so the provider is chosen with
/// the EDUQUEST_DB_PROVIDER environment variable (see scripts/add-migration.sh), never at runtime from here.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EduQuestDbContext>
{
    public EduQuestDbContext CreateDbContext(string[] args)
    {
        var provider = Environment.GetEnvironmentVariable("EDUQUEST_DB_PROVIDER") ?? "Postgres";
        var builder = new DbContextOptionsBuilder<EduQuestDbContext>();
        if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            builder.UseSqlite("Data Source=design-time.db");
        else
            builder.UseNpgsql("Host=localhost;Database=eduquest;Username=eduquest;Password=eduquest");
        return new EduQuestDbContext(builder.Options);
    }
}
