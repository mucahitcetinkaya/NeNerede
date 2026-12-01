using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using NeNerede.Domain.Categories;
using NeNerede.Domain.Common;
using NeNerede.Domain.Locations;
using NeNerede.Domain.Shops;

namespace NeNerede.Infrastructure.Persistence.Seed;

/// <summary>
/// Başlangıç verisini yükler: iller, ilçeler, kategoriler ve (geliştirmede) demo dükkanlar.
/// </summary>
public static class DatabaseSeeder
{
    private static readonly string[] StarterCategories =
    [
        "Berber", "Kuaför", "Restoran", "Kafe", "Fırın", "Terzi", "Tamirci", "Oto servis", "Eczane", "Market"
    ];

    /// <summary>
    /// 81 il + ilçelerini cities.json'dan, 10 başlangıç kategorisini koddan ekler.
    /// Her tablo için önce 'boş mu?' bakar: doluysa dokunmaz. Bu yüzden cities.json'a sonradan ilçe eklesen mevcut veritabanına yansımaz
    /// (bunu yönetici sürümünde çözeceğiz).
    /// </summary>
    public static async Task SeedReferenceDataAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (!await db.Cities.AnyAsync(ct))
        {
            var cities = ReadCities().Select(source => new City
            {
                Name = source.Name,
                PlateCode = source.PlateCode,
                Districts = source.Districts.Distinct().Select(name => new District { Name = name }).ToList()
            });

            db.Cities.AddRange(cities);
        }

        if (!await db.Categories.AnyAsync(ct))
        {
            db.Categories.AddRange(StarterCategories.Select(Category.Create));
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Liste ucu boş dönmesin diye İstanbul/Ümraniye'ye 3 sahte dükkan ekler (sadece geliştirme). Dükkan tablosu doluysa hiçbir şey yapmaz.
    /// </summary>
    public static async Task SeedDemoShopsAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Shops.IgnoreQueryFilters().AnyAsync(ct))
        {
            return;
        }

        var city = await db.Cities.SingleAsync(c => c.Name == "İstanbul", ct);
        var district = await db.Districts.SingleAsync(d => d.CityId == city.Id && d.Name == "Ümraniye", ct);
        var barber = await db.Categories.SingleAsync(c => c.Slug == "berber", ct);
        var cafe = await db.Categories.SingleAsync(c => c.Slug == "kafe", ct);

        Shop Create(string name, Category category, string address, string phone)
        {
            var shop = new Shop
            {
                Name = name,
                Slug = Slug.From(name),
                CityId = city.Id,
                DistrictId = district.Id,
                CategoryId = category.Id,
                Address = address,
                Phone = phone,
                WhatsAppNumber = phone
            };
            shop.Publish();
            return shop;
        }

        db.Shops.AddRange(
            Create("Demo Berber Ahmet", barber, "Demo Mah. 1. Sk. No:1 Ümraniye", "05000000001"),
            Create("Demo Berber Mehmet", barber, "Demo Mah. 2. Sk. No:2 Ümraniye", "05000000002"),
            Create("Demo Kafe Çınar", cafe, "Demo Mah. 3. Sk. No:3 Ümraniye", "05000000003"));

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// cities.json dosyasını okur. Dosya derlemenin İÇİNE gömülüdür (EmbeddedResource), diskte yol aramaya gerek kalmaz.
    /// </summary>
    private static List<CitySource> ReadCities()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith("cities.json", StringComparison.Ordinal));

        using var stream = assembly.GetManifestResourceStream(resource)!;
        return JsonSerializer.Deserialize<List<CitySource>>(stream)
               ?? throw new InvalidOperationException("cities.json is empty.");
    }

    /// <summary>
    /// cities.json'daki bir ilin şekli: il (ad), plaka, ilceleri (ilçe adları listesi).
    /// </summary>
    private sealed record CitySource(
        [property: JsonPropertyName("il")] string Name,
        [property: JsonPropertyName("plaka")] int PlateCode,
        [property: JsonPropertyName("ilceleri")] List<string> Districts);
}
