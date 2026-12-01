using ClinicSpace.Application.Abstractions;
using ClinicSpace.Application.Seeding;
using ClinicSpace.Infrastructure.Email;
using ClinicSpace.Infrastructure.Persistence;
using ClinicSpace.Infrastructure.Persistence.Repositories;
using ClinicSpace.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ClinicSpace.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        var connectionString = configuration.GetConnectionString(DatabaseOptions.ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{DatabaseOptions.ConnectionStringName}' is not configured.");

        // SQL Server, code-first. Migrations live in this assembly under Persistence/Migrations.
        services.AddDbContext<ClinicSpaceDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(ClinicSpaceDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure();
            }));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ILocationRepository, LocationRepository>();
        services.AddScoped<IClinicalSpaceRequestRepository, ClinicalSpaceRequestRepository>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        var emailMode = configuration.GetSection(EmailOptions.SectionName).GetValue<string>(nameof(EmailOptions.Mode)) ?? EmailModes.File;
        if (string.Equals(emailMode, EmailModes.Smtp, StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        }
        else
        {
            services.AddScoped<IEmailSender, FileEmailSender>();
        }

        return services;
    }

    /// <summary>Applies pending EF Core migrations (if enabled) and runs the idempotent seeder.</summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var options = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        if (options.ApplyMigrationsOnStartup)
        {
            // Creates the database if needed, then applies any migrations not yet recorded in
            // dbo.__EFMigrationsHistory, each in its own transaction.
            var db = provider.GetRequiredService<ClinicSpaceDbContext>();
            if (!db.Database.GetMigrations().Any())
            {
                throw new InvalidOperationException(
                    "No EF Core migrations were found. Generate the initial migration once, then start the API again: " +
                    "dotnet ef migrations add InitialCreate --project src/ClinicSpace.Infrastructure " +
                    "--startup-project src/ClinicSpace.Api --output-dir Persistence/Migrations (see docs/RUNNING.md, step 6).");
            }

            await db.Database.MigrateAsync(cancellationToken);
        }

        await provider.GetRequiredService<DataSeeder>().SeedAsync(cancellationToken);
    }
}
