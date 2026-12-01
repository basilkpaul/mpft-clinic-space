namespace ClinicSpace.Domain.Locations;

public class Region
{
    public const int NameMaxLength = 100;

    private readonly List<Site> _sites = [];

    private Region() { } // EF Core

    public Region(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public IReadOnlyCollection<Site> Sites => _sites;

    public Site AddSite(string name)
    {
        var site = new Site(name, this);
        _sites.Add(site);
        return site;
    }
}
