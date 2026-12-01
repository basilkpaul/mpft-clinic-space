namespace ClinicSpace.Domain.Locations;

public class Site
{
    public const int NameMaxLength = 150;

    private readonly List<Building> _buildings = [];

    private Site() { } // EF Core

    internal Site(string name, Region region)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Region = region;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int RegionId { get; private set; }
    public Region Region { get; private set; } = null!;
    public IReadOnlyCollection<Building> Buildings => _buildings;

    public Building AddBuilding(string name)
    {
        var building = new Building(name, this);
        _buildings.Add(building);
        return building;
    }
}
