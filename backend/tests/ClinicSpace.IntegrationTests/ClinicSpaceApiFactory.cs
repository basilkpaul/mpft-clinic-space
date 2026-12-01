using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClinicSpace.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClinicSpace.IntegrationTests;

/// <summary>
/// Boots the real API (routing, auth, validation, EF Core) against a throwaway SQL Server database
/// created by applying the EF Core migrations, and dropped afterwards. Emails are captured.
///
/// Server: LocalDB by default. Override with the CLINICSPACE_TEST_SQLSERVER environment variable,
/// e.g. "Server=.\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True" (no database name needed).
/// </summary>
public sealed class ClinicSpaceApiFactory : WebApplicationFactory<Program>
{
    private const string DefaultServer = @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _connectionString;
    private readonly string _databaseName = $"ClinicSpaceTests_{Guid.NewGuid():N}";

    public ClinicSpaceApiFactory()
    {
        var server = Environment.GetEnvironmentVariable("CLINICSPACE_TEST_SQLSERVER");
        var builder = new SqlConnectionStringBuilder(string.IsNullOrWhiteSpace(server) ? DefaultServer : server)
        {
            InitialCatalog = _databaseName,
        };
        _connectionString = builder.ConnectionString;
    }

    public CapturingEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:ClinicSpace", _connectionString);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("Seed:Enabled", "true");
        builder.UseSetting("Seed:IncludeSampleRequests", "false");
        builder.UseSetting("RateLimiting:LoginAttemptsPerMinute", "1000");
        builder.UseSetting("Notifications:AppBaseUrl", "https://clinicspace.test");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    /// <summary>Creates an HTTPS client (the auth cookie is Secure outside Development) with cookie handling.</summary>
    public HttpClient CreateBrowserClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true,
            AllowAutoRedirect = false,
        });
        client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    public async Task<HttpClient> SignInAsync(string email, string password)
    {
        var client = CreateBrowserClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        return client;
    }

    public Task<HttpClient> SignInAsRequesterAsync(string email = "riley.green@example.nhs.uk") => SignInAsync(email, "Password123!");

    public Task<HttpClient> SignInAsAdministratorAsync() => SignInAsync("pat.jones@example.nhs.uk", "AdminPass!23");

    /// <summary>Runs a scalar query against the test database (for asserting on the schema/journal).</summary>
    public async Task<object?> ScalarAsync(string sql)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        DropDatabase();
    }

    private void DropDatabase()
    {
        try
        {
            SqlConnection.ClearAllPools();
            var master = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = "master" };
            using var connection = new SqlConnection(master.ConnectionString);
            connection.Open();
            using var command = new SqlCommand(
                $"""
                IF DB_ID(N'{_databaseName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{_databaseName}];
                END
                """,
                connection);
            command.ExecuteNonQuery();
        }
        catch (SqlException)
        {
            // Best effort clean-up; a leftover ClinicSpaceTests_* database can be dropped manually.
        }
    }
}

public sealed class CapturingEmailSender : IEmailSender
{
    private readonly List<EmailMessage> _sent = [];

    public IReadOnlyList<EmailMessage> Sent
    {
        get
        {
            lock (_sent)
            {
                return _sent.ToList();
            }
        }
    }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        lock (_sent)
        {
            _sent.Add(message);
        }

        return Task.CompletedTask;
    }
}
