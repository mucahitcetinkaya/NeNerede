using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NeNerede.Application.Abstractions;
using NeNerede.Infrastructure.Identity;
using NeNerede.Infrastructure.Persistence;

namespace NeNerede.Infrastructure;

/// <summary>
/// Infrastructure katmanı kendi servislerini (veritabanı, repository, kimlik) sisteme kendisi tanıtır.
/// </summary>
public static class DependencyInjection
{
    public const string ConnectionStringName = "Default";

    /// <summary>
    /// Program.cs'in çağırdığı tek giriş. Sırayla:
    /// 1) Bağlantı dizesini ayarlardan okur (yoksa açıklayıcı hata verip başlamayı reddeder).
    /// 2) Veritabanı adını Database:Name ayarına göre değiştirir (her sürümün kendi veritabanı: NeNerede0, 1, 2).
    /// 3) AppDbContext'i SQL Server ile kaydeder (bağlantı koparsa yeniden dener).
    /// 4) IRepository ve IReadRepository istenirse EfRepository verilir (açık generic: her varlık için ayrı yazılmaz).
    /// 5) (backend1 ve sonrası) Kimlik servislerini kaydeder.
    /// Burada hiçbir SQL çalışmaz, yalnızca 'ne verilecek' listesi yazılır.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string 'ConnectionStrings:{ConnectionStringName}' is missing. " +
                "In development set it with: dotnet user-secrets set \"ConnectionStrings:Default\" \"<value>\" " +
                "--project src/NeNerede.Api");

        // Every version folder has its own database (NeNerede0, NeNerede1, ...). The name comes from appsettings.json,
        // so one secret connection string (server, user, password) works for every version.
        connectionString = DatabaseName.Apply(connectionString, configuration[DatabaseName.SettingName]);

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped(typeof(IReadRepository<>), typeof(EfRepository<>));

        services.AddIdentityServices(configuration);

        return services;
    }
}
