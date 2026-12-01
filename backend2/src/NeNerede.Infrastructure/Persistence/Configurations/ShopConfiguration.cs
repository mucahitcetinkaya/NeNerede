using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NeNerede.Domain.Shops;
using NeNerede.Infrastructure.Identity;

namespace NeNerede.Infrastructure.Persistence.Configurations;

/// <summary>
/// Shops tablosunun kuralları: uzunluklar, benzersiz slug, ilişkiler ve gizli silme filtresi.
/// </summary>
public sealed class ShopConfiguration : IEntityTypeConfiguration<Shop>
{
    /// <summary>
    /// Önemli kurallar: Slug benzersiz; Status yazı olarak saklanır; kategori/il/ilçe silinmesi dükkan varsa engellenir (Restrict);
    /// HasQueryFilter ile IsDeleted olan dükkanlar bütün sorgulardan otomatik elenir (yumuşak silme).
    /// </summary>
    public void Configure(EntityTypeBuilder<Shop> builder)
    {
        builder.ToTable("Shops");

        builder.Property(s => s.Name).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Slug).IsRequired().HasMaxLength(220);
        builder.Property(s => s.Description).HasMaxLength(2000);
        builder.Property(s => s.Address).HasMaxLength(500);
        builder.Property(s => s.Phone).HasMaxLength(30);
        builder.Property(s => s.WhatsAppNumber).HasMaxLength(30);
        builder.Property(s => s.OwnerId).HasMaxLength(450);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(s => s.Slug).IsUnique();
        builder.HasIndex(s => new { s.DistrictId, s.CategoryId, s.Status });

        // Restrict avoids "multiple cascade paths" on SQL Server and protects shops from accidental deletes.
        builder.HasOne(s => s.Category).WithMany().HasForeignKey(s => s.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.City).WithMany().HasForeignKey(s => s.CityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.District).WithMany().HasForeignKey(s => s.DistrictId).OnDelete(DeleteBehavior.Restrict);

        // The owner is an Identity user. Nullable for now so seeded demo shops can exist without an owner.
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(s => s.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(s => !s.IsDeleted);
    }
}
