using Ardalis.Specification;
using NeNerede.Domain.Shops;

namespace NeNerede.Application.Shops.Specifications;

/// <summary>
/// Sorgu tarifi: bir esnafın (silinmemiş) dükkanları, yeniden eskiye. Kategori, ilçe ve saatler birlikte yüklenir (Include).
/// </summary>
public sealed class ShopsOfOwnerSpec : Specification<Shop>
{
    /// <summary>
    /// Where OwnerId == ownerId: başkasının dükkanı listeye hiç girmez.
    /// </summary>
    public ShopsOfOwnerSpec(string ownerId)
    {
        Query
            .Where(s => s.OwnerId == ownerId)
            .Include(s => s.Category)
            .Include(s => s.District)
            .Include(s => s.WorkingHours)
            .OrderByDescending(s => s.CreatedAt);
    }
}

/// <summary>
/// SAHİPLİK KONTROLÜNÜN KALBİ. Dükkan kimliği VE sahibi birlikte süzülür.
/// Başkasının dükkanı veritabanından hiç gelmez, servis 'bulunamadı' der (404).
/// Yani 'yok' ile 'senin değil' aynı cevabı verir; dükkanın var olup olmadığı bile sızmaz (ADR-006).
/// </summary>
public sealed class ShopOfOwnerSpec : Specification<Shop>
{
    /// <summary>
    /// Where Id == shopId VE OwnerId == ownerId, ayrıca kategori, ilçe ve saatler yüklenir.
    /// </summary>
    public ShopOfOwnerSpec(int shopId, string ownerId)
    {
        Query
            .Where(s => s.Id == shopId && s.OwnerId == ownerId)
            .Include(s => s.Category)
            .Include(s => s.District)
            .Include(s => s.WorkingHours);
    }
}

/// <summary>
/// Verilen slug ile aynı olan veya 'slug-' ile başlayan tüm slug'ları verir (çakışma kontrolü için).
/// Silinmiş dükkanlar DA dahildir (IgnoreQueryFilters): veritabanı sütunu benzersizdir ve eski adres başkasına geçmemeli.
/// </summary>
public sealed class SlugsLikeSpec : Specification<Shop, string>
{
    /// <summary>
    /// prefix = baseSlug + '-' ; Select(s.Slug) ile yalnız slug metinleri döner (tüm dükkan değil).
    /// </summary>
    public SlugsLikeSpec(string baseSlug)
    {
        var prefix = baseSlug + "-";

        Query
            .IgnoreQueryFilters()
            .Where(s => s.Slug == baseSlug || s.Slug.StartsWith(prefix))
            .Select(s => s.Slug);
    }
}

/// <summary>
/// Herkese açık sayfa için: slug'a göre yayındaki, silinmemiş dükkan; il, ilçe, kategori ve saatler birlikte yüklenir.
/// </summary>
public sealed class PublishedShopBySlugSpec : Specification<Shop>
{
    /// <summary>
    /// Taslak ve durdurulmuş dükkanlar burada elenir, böylece slug'ı bilen biri bile taslağı göremez.
    /// </summary>
    public PublishedShopBySlugSpec(string slug)
    {
        Query
            .Where(s => s.Slug == slug && !s.IsDeleted && s.Status == ShopStatus.Published)
            .Include(s => s.Category)
            .Include(s => s.City)
            .Include(s => s.District)
            .Include(s => s.WorkingHours);
    }
}
