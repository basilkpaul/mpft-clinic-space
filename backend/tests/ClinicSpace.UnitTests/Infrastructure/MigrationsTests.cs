using ClinicSpace.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ClinicSpace.UnitTests.Infrastructure;

/// <summary>
/// Guards the code-first workflow without needing a database: building the model and comparing it
/// with the migrations' snapshot does not open a connection.
/// </summary>
public class MigrationsTests
{
    private static ClinicSpaceDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ClinicSpaceDbContext>()
            .UseSqlServer("Server=unused;Database=unused")
            .Options);

    [Fact]
    public void Model_has_no_changes_missing_from_the_migrations()
    {
        using var db = CreateContext();

        // Fails if an entity/configuration change was made without running
        // `dotnet ef migrations add <Name>` (see README / docs/RUNNING.md).
        Assert.False(db.Database.HasPendingModelChanges(),
            "The EF Core model has changes that are not in a migration. Run: dotnet ef migrations add <Name> " +
            "--project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api --output-dir Persistence/Migrations");
    }

    [Fact]
    public void Initial_migration_is_present_and_migrations_are_ordered()
    {
        using var db = CreateContext();

        var migrations = db.Database.GetMigrations().ToList();

        Assert.True(migrations.Count > 0,
            "No migrations found. Generate the initial migration: dotnet ef migrations add InitialCreate " +
            "--project src/ClinicSpace.Infrastructure --startup-project src/ClinicSpace.Api --output-dir Persistence/Migrations");

        // The id's timestamp depends on when the migration was generated, so match on the name.
        Assert.EndsWith("_InitialCreate", migrations[0], StringComparison.Ordinal);
        Assert.Equal(migrations.Order(StringComparer.Ordinal).ToList(), migrations);
    }

    [Fact]
    public void Initial_migration_creates_every_table_and_check_constraint()
    {
        using var db = CreateContext();
        var generator = db.GetService<IMigrationsSqlGenerator>();
        var migrationsAssembly = db.GetService<IMigrationsAssembly>();
        var initialId = migrationsAssembly.Migrations.Keys.Single(id => id.EndsWith("_InitialCreate", StringComparison.Ordinal));
        var migration = migrationsAssembly.CreateMigration(migrationsAssembly.Migrations[initialId], db.Database.ProviderName!);

        var sql = string.Join("\n", generator.Generate(migration.UpOperations).Select(c => c.CommandText));

        foreach (var table in new[] { "Users", "Regions", "Sites", "Buildings", "ClinicalSpaceRequests", "RequestStatusChanges" })
        {
            Assert.Contains($"CREATE TABLE [{table}]", sql, StringComparison.Ordinal);
        }

        foreach (var check in new[]
                 {
                     "CK_Users_Role", "CK_ClinicalSpaceRequests_Status", "CK_ClinicalSpaceRequests_EndAfterStart",
                     "CK_ClinicalSpaceRequests_DecisionConsistent", "CK_ClinicalSpaceRequests_RejectionHasReason",
                     "CK_RequestStatusChanges_FromStatus", "CK_RequestStatusChanges_ToStatus",
                 })
        {
            Assert.Contains(check, sql, StringComparison.Ordinal);
        }
    }
}
