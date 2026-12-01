using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NeNerede.Domain.Shops;

namespace NeNerede.Infrastructure.Persistence.Configurations;

/// <summary>
/// ShopWorkingHours tablosunun kuralları.
/// </summary>
public sealed class ShopWorkingHourConfiguration : IEntityTypeConfiguration<ShopWorkingHour>
{
    /// <summary>
    /// (Dükkan, gün) benzersiz: bir dükkanın bir gün için tek satırı olur. Saatler SQL Server 'time' tipinde.
    /// Dükkan silinirse saatleri de silinir; silinmiş dükkanın saatleri sorgularda gizlenir.
    /// </summary>
    public void Configure(EntityTypeBuilder<ShopWorkingHour> builder)
    {
        builder.ToTable("ShopWorkingHours");

        // One row per weekday and shop.
        builder.HasIndex(w => new { w.ShopId, w.Day }).IsUnique();

        // TimeOnly maps to the SQL Server "time" type.
        builder.Property(w => w.OpensAt).HasColumnType("time(0)");
        builder.Property(w => w.ClosesAt).HasColumnType("time(0)");

        builder.HasOne(w => w.Shop)
            .WithMany(s => s.WorkingHours)
            .HasForeignKey(w => w.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        // Same rule as Shop: hours of a deleted shop are hidden too.
        builder.HasQueryFilter(w => !w.Shop!.IsDeleted);
    }
}
