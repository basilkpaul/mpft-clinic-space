namespace ClinicSpace.Application.Locations;

public sealed record BuildingDto(int Id, string Name);

public sealed record SiteDto(int Id, string Name, IReadOnlyList<BuildingDto> Buildings);

public sealed record RegionDto(int Id, string Name, IReadOnlyList<SiteDto> Sites);
