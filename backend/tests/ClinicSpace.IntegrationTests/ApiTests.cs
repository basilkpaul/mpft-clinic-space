using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClinicSpace.IntegrationTests;

public sealed class ApiTests(ClinicSpaceApiFactory factory) : IClassFixture<ClinicSpaceApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static object NewRequestBody(int buildingId, int daysAhead = 10) => new
    {
        costCode = "CC-1001",
        budgetHolderName = "Dr Priya Shah",
        budgetHolderEmail = "priya.shah@example.nhs.uk",
        buildingId,
        start = DateTimeOffset.UtcNow.Date.AddDays(daysAhead).AddHours(9),
        end = DateTimeOffset.UtcNow.Date.AddDays(daysAhead).AddHours(12),
        sinkRequired = true,
        clinicalCouchRequired = false,
        additionalRequirements = "Hearing loop",
        termsAccepted = true,
    };

    private static async Task<int> FirstBuildingIdAsync(HttpClient client)
    {
        using var doc = JsonDocument.Parse(await client.GetStringAsync("/api/locations"));
        return doc.RootElement[0].GetProperty("sites")[0].GetProperty("buildings")[0].GetProperty("id").GetInt32();
    }

    private static async Task<JsonElement> CreateRequestAsync(HttpClient requester)
    {
        var response = await requester.PostAsJsonAsync("/api/requests", NewRequestBody(await FirstBuildingIdAsync(requester)));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Json);
    }

    [Fact]
    public async Task Sign_in_with_wrong_password_is_unauthorised()
    {
        var client = factory.CreateBrowserClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "riley.green@example.nhs.uk", password = "nope" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Sign_in_returns_profile_and_me_reflects_the_session()
    {
        var client = await factory.SignInAsAdministratorAsync();

        var me = await client.GetFromJsonAsync<JsonElement>("/api/auth/me");

        Assert.Equal("Pat Jones", me.GetProperty("fullName").GetString());
        Assert.Equal("Administrator", me.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Api_requires_authentication()
    {
        var response = await factory.CreateBrowserClient().GetAsync("/api/requests/mine");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task State_changing_calls_without_the_anti_forgery_header_are_rejected()
    {
        var client = await factory.SignInAsRequesterAsync();
        client.DefaultRequestHeaders.Remove("X-Requested-With");

        var response = await client.PostAsJsonAsync("/api/requests", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Locations_are_seeded_from_the_exercise_data()
    {
        var client = await factory.SignInAsRequesterAsync();

        using var doc = JsonDocument.Parse(await client.GetStringAsync("/api/locations"));
        var regions = doc.RootElement.EnumerateArray().ToList();

        Assert.Equal(11, regions.Count);
        Assert.Equal(22, regions.Sum(r => r.GetProperty("sites").GetArrayLength()));
        Assert.Equal(44, regions.Sum(r => r.GetProperty("sites").EnumerateArray().Sum(s => s.GetProperty("buildings").GetArrayLength())));
    }

    [Fact]
    public async Task Invalid_request_returns_field_errors()
    {
        var client = await factory.SignInAsRequesterAsync();

        var response = await client.PostAsJsonAsync("/api/requests", new { costCode = "", termsAccepted = false });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty("costCode", out _));
        Assert.True(errors.TryGetProperty("termsAccepted", out _));
        Assert.True(errors.TryGetProperty("buildingId", out _));
    }

    [Fact]
    public async Task Requester_creates_request_and_sees_it_in_my_requests()
    {
        var client = await factory.SignInAsRequesterAsync("morgan.wood@example.nhs.uk");

        var created = await CreateRequestAsync(client);
        var mine = await client.GetFromJsonAsync<JsonElement>("/api/requests/mine");

        Assert.Equal("Submitted", created.GetProperty("status").GetString());
        var item = Assert.Single(mine.EnumerateArray());
        Assert.Equal(created.GetProperty("id").GetInt32(), item.GetProperty("id").GetInt32());
        Assert.Equal("Morgan Wood", item.GetProperty("requesterName").GetString());
    }

    [Fact]
    public async Task Requesters_cannot_use_admin_endpoints_or_see_other_peoples_requests()
    {
        var owner = await factory.SignInAsRequesterAsync("sara.khan@example.nhs.uk");
        var other = await factory.SignInAsRequesterAsync("jamie.clarke@example.nhs.uk");
        var created = await CreateRequestAsync(owner);
        var id = created.GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync("/api/admin/requests")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.PostAsJsonAsync($"/api/admin/requests/{id}/accept", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/requests/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/requests/{id}")).StatusCode);
    }

    [Fact]
    public async Task Administrators_cannot_create_requests()
    {
        var admin = await factory.SignInAsAdministratorAsync();

        var response = await admin.PostAsJsonAsync("/api/requests", NewRequestBody(await FirstBuildingIdAsync(admin)));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_accepts_request_requester_is_emailed_and_sees_new_status()
    {
        var requester = await factory.SignInAsRequesterAsync("lee.wilson@example.nhs.uk");
        var admin = await factory.SignInAsAdministratorAsync();
        var id = (await CreateRequestAsync(requester)).GetProperty("id").GetInt32();

        var list = await admin.GetFromJsonAsync<JsonElement>("/api/admin/requests?status=Submitted&pageSize=100");
        Assert.Contains(list.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetInt32() == id);

        var response = await admin.PostAsJsonAsync($"/api/admin/requests/{id}/accept", new { comment = "Room 3 reserved" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var detail = await requester.GetFromJsonAsync<JsonElement>($"/api/requests/{id}");
        Assert.Equal("Accepted", detail.GetProperty("status").GetString());
        Assert.Equal("Pat Jones", detail.GetProperty("decidedByName").GetString());
        Assert.Equal(2, detail.GetProperty("history").GetArrayLength());

        Assert.Contains(factory.Emails.Sent, e =>
            e.ToAddress == "lee.wilson@example.nhs.uk" &&
            e.Subject.Contains("accepted", StringComparison.Ordinal) &&
            e.TextBody.Contains($"https://clinicspace.test/requests/{id}", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Reject_requires_reason_and_cannot_be_repeated()
    {
        var requester = await factory.SignInAsRequesterAsync("casey.hughes@example.nhs.uk");
        var admin = await factory.SignInAsAdministratorAsync();
        var id = (await CreateRequestAsync(requester)).GetProperty("id").GetInt32();

        var noReason = await admin.PostAsJsonAsync($"/api/admin/requests/{id}/reject", new { comment = "" });
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);

        var rejected = await admin.PostAsJsonAsync($"/api/admin/requests/{id}/reject", new { comment = "Building closed" });
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);

        var again = await admin.PostAsJsonAsync($"/api/admin/requests/{id}/accept", new { });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        var mine = await requester.GetFromJsonAsync<JsonElement>("/api/requests/mine");
        Assert.Equal("Rejected", mine[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Admin_list_supports_search_and_rejects_bad_filters()
    {
        var requester = await factory.SignInAsRequesterAsync("taylor.patel@example.nhs.uk");
        var admin = await factory.SignInAsAdministratorAsync();
        await CreateRequestAsync(requester);

        var result = await admin.GetFromJsonAsync<JsonElement>("/api/admin/requests?search=taylor.patel&sortBy=Start&descending=false");
        Assert.True(result.GetProperty("totalCount").GetInt32() >= 1);
        Assert.All(result.GetProperty("items").EnumerateArray(), i => Assert.Equal("Taylor Patel", i.GetProperty("requesterName").GetString()));

        var bad = await admin.GetAsync("/api/admin/requests?status=Pending");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task Unknown_api_route_is_a_problem_details_404()
    {
        var client = await factory.SignInAsRequesterAsync();

        var response = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Migrations_are_applied_and_recorded()
    {
        // Starting the factory has already run Database.MigrateAsync().
        await factory.SignInAsRequesterAsync();

        var applied = await factory.ScalarAsync("SELECT COUNT(*) FROM dbo.__EFMigrationsHistory WHERE MigrationId LIKE N'%[_]InitialCreate'");
        var tables = await factory.ScalarAsync(
            "SELECT COUNT(*) FROM sys.tables WHERE name IN (N'Users', N'Regions', N'Sites', N'Buildings', N'ClinicalSpaceRequests', N'RequestStatusChanges')");

        Assert.Equal(1, Convert.ToInt32(applied, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(6, Convert.ToInt32(tables, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task Database_rejects_a_rejected_request_without_a_reason()
    {
        // Defence in depth: the CHECK constraint protects data integrity even outside the API.
        await factory.SignInAsRequesterAsync();

        var ex = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => factory.ScalarAsync("""
            INSERT INTO dbo.ClinicalSpaceRequests
                (RequesterId, CostCode, BudgetHolderName, BudgetHolderEmail, BuildingId, StartUtc, EndUtc,
                 SinkRequired, ClinicalCouchRequired, TermsAcceptedAtUtc, Status, DecidedById, DecidedAtUtc,
                 CreatedAtUtc, UpdatedAtUtc, Version)
            SELECT TOP 1 u.Id, N'CC1', N'Name', N'a@b.nhs.uk', b.Id, DATEADD(day, 30, SYSUTCDATETIME()), DATEADD(day, 30, DATEADD(hour, 1, SYSUTCDATETIME())),
                 0, 0, SYSUTCDATETIME(), N'Rejected', u.Id, SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME(), NEWID()
            FROM dbo.Users u CROSS JOIN dbo.Buildings b;
            """));

        Assert.Contains("CK_ClinicalSpaceRequests_RejectionHasReason", ex.Message, StringComparison.Ordinal);
    }
}
