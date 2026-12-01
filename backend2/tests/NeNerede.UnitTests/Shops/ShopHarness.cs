using Microsoft.EntityFrameworkCore;
using NeNerede.Application.Shops;
using NeNerede.Application.Shops.Management;
using NeNerede.Domain.Categories;
using NeNerede.Domain.Locations;
using NeNerede.Infrastructure.Persistence;

namespace NeNerede.UnitTests.Shops;

/// <summary>
/// The real services and the real repository on top of an in-memory database. Nothing is mocked,
/// so ownership checks, specifications and mapping are exercised together without SQL Server.
/// </summary>
public sealed class ShopHarness : IDisposable
{
    public const string OwnerA = "owner-a";
    public const string OwnerB = "owner-b";

    private readonly AppDbContext _db;

    public IOwnerShopService Owner { get; }

    public IShopService Public { get; }

    public int CategoryId { get; private set; }
    public int InactiveCategoryId { get; private set; }
    public int DistrictId { get; private set; }
    public int OtherDistrictId { get; private set; }

    public ShopHarness()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(options);

        Seed();

        var shops = new EfRepository<NeNerede.Domain.Shops.Shop>(_db);
        var categories = new EfRepository<Category>(_db);
        var districts = new EfRepository<District>(_db);
        Owner = new OwnerShopService(shops, categories, districts);
        Public = new ShopService(shops);
    }

    private void Seed()
    {
        var city = new City { Name = "Test İl", PlateCode = 99 };
        city.Districts.Add(new District { Name = "Ümraniye" });
        city.Districts.Add(new District { Name = "Kadıköy" });
        _db.Cities.Add(city);

        var barber = Category.Create("Berber");
        var old = Category.Create("Eski kategori");
        old.IsActive = false;
        _db.Categories.AddRange(barber, old);
        _db.SaveChanges();

        CategoryId = barber.Id;
        InactiveCategoryId = old.Id;
        DistrictId = city.Districts.Single(d => d.Name == "Ümraniye").Id;
        OtherDistrictId = city.Districts.Single(d => d.Name == "Kadıköy").Id;
    }

    public ShopDetailsRequest Details(
        string name = "Ali Berber", string? phone = "05321234567", string? whatsApp = null, int? districtId = null)
        => new(name, CategoryId, districtId ?? DistrictId, "Açıklama", "Adres 1", phone, whatsApp);

    /// <summary>Creates a shop for the owner and returns it. The test fails if creation fails.</summary>
    public async Task<OwnerShopResponse> CreateAsync(string ownerId = OwnerA, string name = "Ali Berber")
    {
        var result = await Owner.CreateAsync(ownerId, Details(name));
        Assert.True(result.IsSuccess, result.Error?.Message);
        return result.Value;
    }

    /// <summary>Monday to Saturday 09:00-18:00, Sunday closed.</summary>
    public static SetWorkingHoursRequest Week(TimeOnly? opens = null, TimeOnly? closes = null)
    {
        var days = Enum.GetValues<DayOfWeek>()
            .Select(day => day == DayOfWeek.Sunday
                ? new WorkingHourItem(day, true, null, null)
                : new WorkingHourItem(day, false, opens ?? new TimeOnly(9, 0), closes ?? new TimeOnly(18, 0)))
            .ToList();
        return new SetWorkingHoursRequest(days);
    }

    public void Dispose() => _db.Dispose();
}
