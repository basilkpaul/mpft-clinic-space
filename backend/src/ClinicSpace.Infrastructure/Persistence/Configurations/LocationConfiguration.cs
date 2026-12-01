using ClinicSpace.Domain.Locations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicSpace.Infrastructure.Persistence.Configurations;

internal sealed class RegionConfiguration : IEntityTypeConfiguration<Region>
{
    public void Configure(EntityTypeBuilder<Region> builder)
    {
        builder.ToTable("Regions");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Name).HasMaxLength(Region.NameMaxLength).IsRequired();
        builder.HasIndex(r => r.Name).IsUnique();

        builder.HasMany(r => r.Sites)
            .WithOne(s => s.Region)
            .HasForeignKey(s => s.RegionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(r => r.Sites).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> builder)
    {
        builder.ToTable("Sites");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).HasMaxLength(Site.NameMaxLength).IsRequired();
        builder.HasIndex(s => new { s.RegionId, s.Name }).IsUnique();

        builder.HasMany(s => s.Buildings)
            .WithOne(b => b.Site)
            .HasForeignKey(b => b.SiteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(s => s.Buildings).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class BuildingConfiguration : IEntityTypeConfiguration<Building>
{
    public void Configure(EntityTypeBuilder<Building> builder)
    {
        builder.ToTable("Buildings");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Name).HasMaxLength(Building.NameMaxLength).IsRequired();
        builder.HasIndex(b => new { b.SiteId, b.Name }).IsUnique();
    }
}
