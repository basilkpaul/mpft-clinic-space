namespace ClinicSpace.Domain.Locations;

public class Building
{
    public const int NameMaxLength = 150;

    private Building() { } // EF Core

    internal Building(string name, Site site)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Site = site;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int SiteId { get; private set; }
    public Site Site { get; private set; } = null!;
}
