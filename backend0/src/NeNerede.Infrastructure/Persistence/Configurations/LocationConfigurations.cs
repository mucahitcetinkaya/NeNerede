using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NeNerede.Domain.Locations;

namespace NeNerede.Infrastructure.Persistence.Configurations;

/// <summary>
/// Cities tablosunun kuralları.
/// </summary>
public sealed class CityConfiguration : IEntityTypeConfiguration<City>
{
    /// <summary>
    /// Plaka kodu ve il adı benzersiz. İl silinirse ilçeleri de silinir (Cascade).
    /// </summary>
    public void Configure(EntityTypeBuilder<City> builder)
    {
        builder.ToTable("Cities");
        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(c => c.PlateCode).IsUnique();
        builder.HasIndex(c => c.Name).IsUnique();

        builder.HasMany(c => c.Districts)
            .WithOne(d => d.City)
            .HasForeignKey(d => d.CityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Districts tablosunun kuralları.
/// </summary>
public sealed class DistrictConfiguration : IEntityTypeConfiguration<District>
{
    /// <summary>
    /// (İl, ilçe adı) ikilisi benzersiz: aynı ilde aynı adlı iki ilçe olamaz (farklı illerde olabilir).
    /// </summary>
    public void Configure(EntityTypeBuilder<District> builder)
    {
        builder.ToTable("Districts");
        builder.Property(d => d.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(d => new { d.CityId, d.Name }).IsUnique();
    }
}
