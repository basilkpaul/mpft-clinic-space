using ClinicSpace.Application.Abstractions;
using ClinicSpace.Domain.Locations;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Persistence.Repositories;

internal sealed class LocationRepository(ClinicSpaceDbContext db) : ILocationRepository
{
    public async Task<IReadOnlyList<Region>> GetHierarchyAsync(CancellationToken cancellationToken) =>
        await db.Regions
            .AsNoTracking()
            .Include(r => r.Sites)
            .ThenInclude(s => s.Buildings)
            .OrderBy(r => r.Name)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public Task<Building?> GetBuildingAsync(int buildingId, CancellationToken cancellationToken) =>
        db.Buildings
            .Include(b => b.Site)
            .ThenInclude(s => s.Region)
            .FirstOrDefaultAsync(b => b.Id == buildingId, cancellationToken);

    public Task<bool> AnyAsync(CancellationToken cancellationToken) => db.Regions.AnyAsync(cancellationToken);

    public void AddRegion(Region region) => db.Regions.Add(region);
}
