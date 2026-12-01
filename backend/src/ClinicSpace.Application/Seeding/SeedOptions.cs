namespace ClinicSpace.Application.Seeding;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>Seed reference data (locations) and the demo users from the exercise data.</summary>
    public bool Enabled { get; set; }

    /// <summary>Also create a handful of example requests in each status, for demonstration.</summary>
    public bool IncludeSampleRequests { get; set; }
}
