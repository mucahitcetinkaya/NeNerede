using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NeNerede.Infrastructure.Identity;
using NeNerede.Infrastructure.Persistence.Seed;

namespace NeNerede.Infrastructure.Persistence;

/// <summary>
/// Uygulama açılırken veritabanını hazırlar. Yalnız Development'ta çağrılır (Program.cs).
/// </summary>
public static class DatabaseInitializer
{
    /// <summary>
    /// Sırayla: 1) MigrateAsync: veritabanı yoksa OLUŞTURUR, bekleyen migration'ları uygular (tablolar burada oluşur).
    /// 2) Referans verisi: iller, ilçeler, kategoriler.  3) (backend1+) roller ve isteğe bağlı admin.  4) Demo dükkanlar.
    /// Her adım 'zaten var mı?' diye bakar, tekrar çalıştırmak güvenlidir. Hata olursa anlamlı bir mesajla loglanıp yeniden fırlatılır.
    /// Kim çağırır: Program.cs, app.Build()'den sonra. Neden yalnız Development? Canlıda otomatik şema değişikliği risklidir.
    /// </summary>
    public static async Task InitializeAsync(
        IServiceProvider services, bool includeDemoData, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));

        try
        {
            // MigrateAsync creates the database first if it is missing, then creates or updates the tables.
            await db.Database.MigrateAsync(ct);
            await DatabaseSeeder.SeedReferenceDataAsync(db, ct);
            await IdentitySetup.SeedIdentityAsync(scope.ServiceProvider, ct);

            if (includeDemoData)
            {
                await DatabaseSeeder.SeedDemoShopsAsync(db, ct);
            }

            logger.LogInformation("Database {DatabaseName} is ready.", db.Database.GetDbConnection().Database);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Could not prepare the database. Check that SQL Server is running, the user may create databases, " +
                "and ConnectionStrings:Default is correct.");
            throw;
        }
    }
}
