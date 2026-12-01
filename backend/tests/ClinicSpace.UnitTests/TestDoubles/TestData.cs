using ClinicSpace.Domain.Locations;
using ClinicSpace.Domain.Requests;
using ClinicSpace.Domain.Users;

namespace ClinicSpace.UnitTests.TestDoubles;

/// <summary>Builders for domain objects. Ids are normally assigned by the database, so set them via reflection.</summary>
internal static class TestData
{
    public static readonly DateTime Now = new(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);

    public static T WithId<T>(this T entity, int id) where T : class
    {
        typeof(T).GetProperty("Id")!.SetValue(entity, id);
        return entity;
    }

    public static User Requester(int id = 1, string name = "Riley Green", string email = "riley.green@example.nhs.uk") =>
        new User(name, email, UserRole.Requester, Now).WithId(id);

    public static User Administrator(int id = 100, string name = "Pat Jones", string email = "pat.jones@example.nhs.uk") =>
        new User(name, email, UserRole.Administrator, Now).WithId(id);

    public static Building Building()
    {
        var region = new Region("Staffordshire").WithId(1);
        var site = region.AddSite("Stafford Community Health Hub").WithId(10);
        return site.AddBuilding("Alder House").WithId(100);
    }

    public static ClinicalSpaceRequest SubmittedRequest(User? requester = null, int id = 42) =>
        ClinicalSpaceRequest.Submit(
            requester ?? Requester(),
            Building(),
            "cc-1001",
            "Dr Priya Shah",
            "priya.shah@example.nhs.uk",
            Now.AddDays(7),
            Now.AddDays(7).AddHours(3),
            sinkRequired: true,
            clinicalCouchRequired: false,
            additionalRequirements: "  Hearing loop  ",
            Now).WithId(id);
}
