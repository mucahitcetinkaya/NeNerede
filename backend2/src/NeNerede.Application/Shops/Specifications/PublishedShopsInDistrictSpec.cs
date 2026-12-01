using Ardalis.Specification;
using NeNerede.Domain.Shops;

namespace NeNerede.Application.Shops.Specifications;

/// <summary>
/// Sayma sorgusu: bu ilçedeki (ve istenirse bu kategorideki) yayındaki, silinmemiş dükkanlar.
/// Sayfalama için toplam sayıyı bulmakta kullanılır; sayfanın kendisi PublishedShopsInDistrictPageSpec'tedir.
/// </summary>
public sealed class PublishedShopsInDistrictSpec : Specification<Shop>
{
    /// <summary>
    /// Süzgeç kuralı ortak yerde (ShopFilters) olduğu için burada yalnız onu çağırır.
    /// </summary>
    public PublishedShopsInDistrictSpec(int districtId, int? categoryId)
    {
        ShopFilters.PublishedInDistrict(Query, districtId, categoryId);
    }
}

/// <summary>
/// Sayfa sorgusu: aynı süzgeç + ada göre sırala + sayfaya göre atla/al + ShopSummaryResponse şekline çevir.
/// </summary>
public sealed class PublishedShopsInDistrictPageSpec : Specification<Shop, ShopSummaryResponse>
{
    /// <summary>
    /// page ve pageSize'dan Skip((page-1)*pageSize) ve Take(pageSize) hesaplanır.
    /// Select içinde kategori ve ilçe adı (s.Category.Name) ilişkiden alınır, EF bunu JOIN'e çevirir.
    /// </summary>
    public PublishedShopsInDistrictPageSpec(int districtId, int? categoryId, int page, int pageSize)
    {
        ShopFilters.PublishedInDistrict(Query, districtId, categoryId);

        Query
            .OrderBy(s => s.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new ShopSummaryResponse(
                s.Id,
                s.Name,
                s.Slug,
                s.Address,
                s.Phone,
                s.WhatsAppNumber,
                s.Category!.Name,
                s.District!.Name));
    }
}

/// <summary>
/// İki sorgunun ortak süzgeç kuralı tek yerde: aynı kural iki yerde yazılırsa biri unutulup sayı ile liste uyuşmaz hale gelir.
/// </summary>
internal static class ShopFilters
{
    /// <summary>
    /// Kural: silinmemiş + Published + bu ilçe. categoryId verilmişse kategori süzgeci de eklenir.
    /// </summary>
    public static void PublishedInDistrict(ISpecificationBuilder<Shop> query, int districtId, int? categoryId)
    {
        query.Where(s => !s.IsDeleted
                         && s.Status == ShopStatus.Published
                         && s.DistrictId == districtId);

        if (categoryId is not null)
        {
            query.Where(s => s.CategoryId == categoryId);
        }
    }
}
