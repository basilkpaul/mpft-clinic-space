using ClinicSpace.Application.Abstractions;

namespace ClinicSpace.Application.Locations;

public sealed class LocationService(ILocationRepository locations)
{
    /// <summary>
    /// Returns the full Region → Site → Building tree. The dataset is small (tens of rows),
    /// so one call that the client caches is simpler and faster than three cascading calls.
    /// </summary>
    public async Task<IReadOnlyList<RegionDto>> GetHierarchyAsync(CancellationToken cancellationToken)
    {
        var regions = await locations.GetHierarchyAsync(cancellationToken);

        return regions
            .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .Select(r => new RegionDto(
                r.Id,
                r.Name,
                r.Sites
                    .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(s => new SiteDto(
                        s.Id,
                        s.Name,
                        s.Buildings
                            .OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
                            .Select(b => new BuildingDto(b.Id, b.Name))
                            .ToList()))
                    .ToList()))
            .ToList();
    }
}
