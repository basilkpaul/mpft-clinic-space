namespace ClinicSpace.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public const string ConnectionStringName = "ClinicSpace";

    /// <summary>
    /// Apply pending EF Core migrations on start-up (creates the database if it does not exist).
    /// Convenient for development; in controlled environments apply an idempotent migration
    /// script or a migration bundle from the release pipeline instead.
    /// </summary>
    public bool ApplyMigrationsOnStartup { get; set; }
}
