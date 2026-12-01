using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NeNerede.Domain.Categories;

namespace NeNerede.Infrastructure.Persistence.Configurations;

/// <summary>
/// Categories tablosunun kuralları (sütun uzunluğu, zorunluluk, benzersiz indeks). EF Core bu sınıfı kendisi bulur.
/// </summary>
public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    /// <summary>
    /// Tablo adı Categories. Ad (100) ve Slug (120) zorunlu; Slug benzersiz, iki kategori aynı slug'a sahip olamaz.
    /// </summary>
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Slug).IsRequired().HasMaxLength(120);
        builder.HasIndex(c => c.Slug).IsUnique();
    }
}
