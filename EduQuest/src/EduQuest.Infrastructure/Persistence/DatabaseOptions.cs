namespace EduQuest.Infrastructure.Persistence;

public enum DatabaseProvider { Sqlite, Postgres }

/// <summary>Bound from the "Database" configuration section.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Sqlite (zero-setup dev/demo) or Postgres (docker-compose / production).</summary>
    public DatabaseProvider Provider { get; set; } = DatabaseProvider.Sqlite;

    /// <summary>Seed demo family, teacher, admin and question-bank samples on an empty database.</summary>
    public bool SeedDemoData { get; set; } = true;
}
