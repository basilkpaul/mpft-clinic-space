using System.Reflection;
using System.Text.Json;
using ClinicSpace.Application.Abstractions;
using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Domain.Users;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicSpace.Application.Seeding;

/// <summary>
/// Idempotent seeding of the data supplied with the exercise (converted from
/// "Practical Exercise Data - Applications Developer B6.xlsx" into embedded JSON).
/// Each data set is only inserted when its table is empty, so it is safe to run on every start.
/// Demo passwords are hashed on the way in; plain text is never stored in the database.
/// </summary>
public sealed partial class DataSeeder(
    IUserRepository users,
    ILocationRepository locations,
    IClinicalSpaceRequestRepository requests,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider,
    IOptions<SeedOptions> options,
    ILogger<DataSeeder> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled)
        {
            LogSkipped(logger);
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (!await locations.AnyAsync(cancellationToken))
        {
            var rows = ReadResource<LocationRow>("locations.json");
            foreach (var region in BuildHierarchy(rows))
            {
                locations.AddRegion(region);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            LogSeeded(logger, rows.Count, "buildings");
        }

        if (!await users.AnyAsync(cancellationToken))
        {
            var rows = ReadResource<UserRow>("users.json");
            foreach (var row in rows)
            {
                var user = new User(row.Name, row.Email, Enum.Parse<UserRole>(row.Role), now);
                user.SetPasswordHash(passwordHasher.Hash(user, row.Password));
                users.Add(user);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            LogSeeded(logger, rows.Count, "users");
        }

        if (options.Value.IncludeSampleRequests && !await requests.AnyAsync(cancellationToken))
        {
            await SeedSampleRequestsAsync(now, cancellationToken);
        }
    }

    public static IReadOnlyList<Region> BuildHierarchy(IEnumerable<LocationRow> rows)
    {
        var regions = new Dictionary<string, Region>(StringComparer.OrdinalIgnoreCase);
        var sites = new Dictionary<(string, string), Site>();

        foreach (var row in rows)
        {
            if (!regions.TryGetValue(row.Region.Trim(), out var region))
            {
                region = new Region(row.Region);
                regions[region.Name] = region;
            }

            var siteKey = (region.Name.ToUpperInvariant(), row.Site.Trim().ToUpperInvariant());
            if (!sites.TryGetValue(siteKey, out var site))
            {
                site = region.AddSite(row.Site);
                sites[siteKey] = site;
            }

            if (!site.Buildings.Any(b => string.Equals(b.Name, row.Building.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                site.AddBuilding(row.Building);
            }
        }

        return regions.Values.ToList();
    }

    private async Task SeedSampleRequestsAsync(DateTime now, CancellationToken cancellationToken)
    {
        var requesterA = await users.GetByNormalisedEmailAsync(User.NormaliseEmail("riley.green@example.nhs.uk"), cancellationToken);
        var requesterB = await users.GetByNormalisedEmailAsync(User.NormaliseEmail("alex.evans@example.nhs.uk"), cancellationToken);
        var admin = await users.GetByNormalisedEmailAsync(User.NormaliseEmail("pat.jones@example.nhs.uk"), cancellationToken);
        // The hierarchy query is read-only (no tracking), so re-load the chosen buildings
        // through the tracked lookup before attaching them to new requests.
        var regions = await locations.GetHierarchyAsync(cancellationToken);
        var buildingIds = regions.SelectMany(r => r.Sites).SelectMany(s => s.Buildings).Select(b => b.Id).Order().ToList();

        if (requesterA is null || requesterB is null || admin is null || buildingIds.Count < 11)
        {
            return;
        }

        var buildings = new Dictionary<int, Building>();
        foreach (var index in new[] { 0, 3, 5, 10 })
        {
            buildings[index] = (await locations.GetBuildingAsync(buildingIds[index], cancellationToken))!;
        }

        var day = now.Date.AddDays(7);
        var created = now.AddDays(-2);

        var r1 = ClinicalSpaceRequest.Submit(requesterA, buildings[0], "CC-1001", "Dr Priya Shah", "priya.shah@example.nhs.uk",
            day.AddHours(9), day.AddHours(12), true, true, "Wheelchair accessible room if possible.", created);
        var r2 = ClinicalSpaceRequest.Submit(requesterA, buildings[5], "CC-2040", "Mark Lewis", "mark.lewis@example.nhs.uk",
            day.AddDays(2).AddHours(13), day.AddDays(2).AddHours(17), false, true, null, created);
        var r3 = ClinicalSpaceRequest.Submit(requesterB, buildings[10], "MH-330", "Helen Price", "helen.price@example.nhs.uk",
            day.AddDays(3).AddHours(10), day.AddDays(3).AddHours(15), true, false, "Space for group session of 6.", created);
        var r4 = ClinicalSpaceRequest.Submit(requesterB, buildings[3], "MH-330", "Helen Price", "helen.price@example.nhs.uk",
            day.AddDays(5).AddHours(9), day.AddDays(5).AddHours(10), false, false, null, created);

        r2.Accept(admin, "Room 2 has been reserved for you.", now.AddDays(-1));
        r4.Reject(admin, "The building is closed for maintenance on that day.", now.AddDays(-1));

        foreach (var r in new[] { r1, r2, r3, r4 })
        {
            requests.Add(r);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        LogSeeded(logger, 4, "sample requests");
    }

    private static List<T> ReadResource<T>(string fileName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames().Single(n => n.EndsWith($".Seeding.Data.{fileName}", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        return JsonSerializer.Deserialize<List<T>>(stream, JsonOptions) ?? [];
    }

    public sealed record LocationRow(string Region, string Site, string Building);

    private sealed record UserRow(string Name, string Email, string Role, string Password);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeding disabled; skipping")]
    private static partial void LogSkipped(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {Count} {Kind}")]
    private static partial void LogSeeded(ILogger logger, int count, string kind);
}
