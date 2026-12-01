using NeNerede.Application.Abstractions;
using NeNerede.Application.Common;
using NeNerede.Application.Shops.Specifications;
using NeNerede.Domain.Shops;

namespace NeNerede.Application.Shops;

/// <summary>
/// Müşterinin gördüğü dükkan işleri: ilçeye göre liste ve slug ile dükkan sayfası. Esnaf işleri IOwnerShopService'tedir.
/// </summary>
public interface IShopService
{
    /// <summary>
    /// Bir ilçedeki yayındaki dükkanları sayfalı döndürür (isteğe bağlı kategori süzgeci).
    /// </summary>
    Task<PagedResponse<ShopSummaryResponse>> ListByDistrictAsync(
        int districtId, int? categoryId, int page, int pageSize, CancellationToken ct = default);
}

/// <summary>
/// Dükkan listeleme servisinin gerçeği. Salt okunur repository ister: bu serviste yazma yok.
/// </summary>
public sealed class ShopService(IReadRepository<Shop> shops) : IShopService
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    /// <summary>
    /// 1) page ve pageSize güvenli aralığa çekilir (en az 1; sayfa boyutu 1-50, varsayılan 20).
    /// 2) Önce toplam sayı (CountAsync), sonra sayfa (ListAsync) iki ayrı sorguyla alınır.
    /// 3) PagedResponse olarak döner. Sayfa sınırı kötü niyetli 'pageSize=100000' isteğini engeller.
    /// </summary>
    public async Task<PagedResponse<ShopSummaryResponse>> ListByDistrictAsync(
        int districtId, int? categoryId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var total = await shops.CountAsync(new PublishedShopsInDistrictSpec(districtId, categoryId), ct);
        var items = await shops.ListAsync(
            new PublishedShopsInDistrictPageSpec(districtId, categoryId, page, pageSize), ct);

        return new PagedResponse<ShopSummaryResponse>(items, total, page, pageSize);
    }
}
