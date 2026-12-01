using Microsoft.Extensions.DependencyInjection;
using NeNerede.Application.Categories;
using NeNerede.Application.Locations;
using NeNerede.Application.Shops;
using NeNerede.Application.Shops.Management;

namespace NeNerede.Application;

/// <summary>
/// Application katmanı kendi servislerini sisteme kendisi tanıtır; Program.cs tek tek bilmek zorunda kalmaz.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Servisleri bağımlılık enjeksiyonu (DI) listesine yazar: biri arayüzü isterse karşılığındaki sınıfı ver.
    /// AddScoped: her HTTP isteği için bir tane yaratılır, istek bitince atılır.
    /// Kim çağırır: Program.cs, açılışta (henüz hiçbir servis çalışmaz, yalnız liste yazılır).
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ILocationService, LocationService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IShopService, ShopService>();
        services.AddScoped<IOwnerShopService, OwnerShopService>();
        return services;
    }
}
