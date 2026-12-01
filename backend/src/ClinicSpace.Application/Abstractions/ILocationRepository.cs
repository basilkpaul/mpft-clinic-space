using ClinicSpace.Domain.Locations;

namespace ClinicSpace.Application.Abstractions;

public interface ILocationRepository
{
    /// <summary>Returns every region with its sites and buildings loaded, ordered by name.</summary>
    Task<IReadOnlyList<Region>> GetHierarchyAsync(CancellationToken cancellationToken);

    /// <summary>Returns the building with its site and region loaded, or null.</summary>
    Task<Building?> GetBuildingAsync(int buildingId, CancellationToken cancellationToken);

    Task<bool> AnyAsync(CancellationToken cancellationToken);
    void AddRegion(Region region);
}
