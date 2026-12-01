using ClinicSpace.Application.Locations;

namespace ClinicSpace.Api.Endpoints;

public static class LocationEndpoints
{
    public static RouteGroupBuilder MapLocationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/locations").WithTags("Locations");

        group.MapGet("/", async (LocationService locations, CancellationToken ct) =>
                Results.Ok(await locations.GetHierarchyAsync(ct)))
            .Produces<IReadOnlyList<RegionDto>>();

        return group;
    }
}
