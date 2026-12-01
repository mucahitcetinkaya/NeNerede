using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NeNerede.Domain.Categories;
using NeNerede.Domain.Locations;
using NeNerede.Domain.Shops;
using NeNerede.Infrastructure.Identity;

namespace NeNerede.Infrastructure.Persistence;

/// <summary>
/// EF Core'un veritabanı nesnesi: her DbSet bir tablodur. Sorgular ve kayıtlar bu nesne üzerinden SQL'e çevrilir.
/// backend1 ve sonrasında IdentityDbContext'ten türer, bu yüzden kullanıcı/rol tabloları da buradadır.
/// İstek başına bir tane yaratılır (Scoped).
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<City> Cities => Set<City>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Shop> Shops => Set<Shop>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>
    /// Model kurulurken EF Core bunu bir kez çağırır. Bu sınıfta tablo kuralı yazmayız;
    /// Configurations klasöründeki bütün IEntityTypeConfiguration sınıflarını otomatik bulup uygularız (ApplyConfigurationsFromAssembly).
    /// (Identity'li sürümlerde önce base.OnModelCreating çağrılır: Identity tabloları onun işi.)
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identity maps its own tables (AspNetUsers, AspNetRoles, ...) here.
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
