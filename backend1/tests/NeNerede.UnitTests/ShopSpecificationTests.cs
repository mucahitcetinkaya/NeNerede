using NeNerede.Application.Shops.Specifications;
using NeNerede.Domain.Categories;
using NeNerede.Domain.Locations;
using NeNerede.Domain.Shops;

namespace NeNerede.UnitTests;

/// <summary>
/// A Specification is plain data, so it can be tested against an in-memory list without a database.
/// </summary>
public class ShopSpecificationTests
{
    private const int Umraniye = 1;
    private const int Kadikoy = 2;
    private const int Barber = 10;
    private const int Cafe = 11;

    private static Shop NewShop(string name, int districtId, int categoryId, bool publish = true, bool delete = false)
    {
        var shop = new Shop
        {
            Id = Math.Abs(name.GetHashCode()),
            Name = name,
            Slug = name.ToLowerInvariant(),
            DistrictId = districtId,
            CategoryId = categoryId,
            Category = new Category { Id = categoryId, Name = categoryId == Barber ? "Berber" : "Kafe" },
            District = new District { Id = districtId, Name = districtId == Umraniye ? "Ümraniye" : "Kadıköy" }
        };

        if (publish) shop.Publish();
        if (delete) shop.SoftDelete();
        return shop;
    }

    private static readonly List<Shop> Shops =
    [
        NewShop("Zeki Berber", Umraniye, Barber),
        NewShop("Ali Berber", Umraniye, Barber),
        NewShop("Çınar Kafe", Umraniye, Cafe),
        NewShop("Taslak Berber", Umraniye, Barber, publish: false),
        NewShop("Silinmiş Berber", Umraniye, Barber, delete: true),
        NewShop("Kadıköy Berber", Kadikoy, Barber)
    ];

    [Fact]
    public void Count_spec_keeps_only_published_shops_of_the_district()
    {
        var result = new PublishedShopsInDistrictSpec(Umraniye, categoryId: null).Evaluate(Shops);

        Assert.Equal(["Zeki Berber", "Ali Berber", "Çınar Kafe"], result.Select(s => s.Name));
    }

    [Fact]
    public void Category_filter_narrows_the_result()
    {
        var result = new PublishedShopsInDistrictSpec(Umraniye, Barber).Evaluate(Shops);

        Assert.Equal(["Zeki Berber", "Ali Berber"], result.Select(s => s.Name));
    }

    [Fact]
    public void Page_spec_orders_by_name_and_projects_to_the_api_shape()
    {
        var result = new PublishedShopsInDistrictPageSpec(Umraniye, Barber, page: 1, pageSize: 10).Evaluate(Shops).ToList();

        Assert.Equal(["Ali Berber", "Zeki Berber"], result.Select(s => s.Name));
        Assert.All(result, r => Assert.Equal("Berber", r.CategoryName));
        Assert.All(result, r => Assert.Equal("Ümraniye", r.DistrictName));
    }

    [Fact]
    public void Page_spec_returns_the_requested_page()
    {
        var result = new PublishedShopsInDistrictPageSpec(Umraniye, categoryId: null, page: 2, pageSize: 2).Evaluate(Shops).ToList();

        Assert.Single(result);
        Assert.Equal("Zeki Berber", result[0].Name);
    }
}
