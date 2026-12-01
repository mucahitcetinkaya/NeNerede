using NeNerede.Application.Abstractions;
using NeNerede.Application.Common;
using NeNerede.Application.Shops.Specifications;
using NeNerede.Domain.Categories;
using NeNerede.Domain.Common;
using NeNerede.Domain.Locations;
using NeNerede.Domain.Shops;

namespace NeNerede.Application.Shops.Management;

/// <summary>
/// Esnafın kendi dükkanları üzerindeki bütün işleri. Her metot ilk parametre olarak ownerId alır;
/// bu kimlik controller'da TOKEN'dan okunur, istek gövdesinden asla. Böylece kimse başkası adına işlem yapamaz.
/// </summary>
public interface IOwnerShopService
{
    /// <summary>
    /// Yeni dükkan açar. Taslak başlar. Kategori ve ilçe doğrulanır, benzersiz slug üretilir.
    /// </summary>
    Task<Result<OwnerShopResponse>> CreateAsync(string ownerId, ShopDetailsRequest request, CancellationToken ct = default);

    /// <summary>
    /// Esnafın kendi dükkanlarını (taslaklar dahil) döndürür.
    /// </summary>
    Task<IReadOnlyList<OwnerShopResponse>> ListAsync(string ownerId, CancellationToken ct = default);

    /// <summary>
    /// Esnafın tek dükkanını getirir. Başkasınınki veya olmayan için aynı hata: shop_not_found.
    /// </summary>
    Task<Result<OwnerShopResponse>> GetAsync(string ownerId, int shopId, CancellationToken ct = default);

    /// <summary>
    /// Dükkan bilgilerini günceller. Slug değişmez.
    /// </summary>
    Task<Result<OwnerShopResponse>> UpdateAsync(string ownerId, int shopId, ShopDetailsRequest request, CancellationToken ct = default);

    /// <summary>
    /// Haftalık çalışma saatlerini ayarlar (tam 7 gün).
    /// </summary>
    Task<Result<OwnerShopResponse>> SetWorkingHoursAsync(string ownerId, int shopId, SetWorkingHoursRequest request, CancellationToken ct = default);

    /// <summary>
    /// Dükkanı yayına alır. Telefon veya WhatsApp numarası şart.
    /// </summary>
    Task<Result<OwnerShopResponse>> PublishAsync(string ownerId, int shopId, CancellationToken ct = default);

    /// <summary>
    /// Dükkanı yayından kaldırıp taslağa döndürür.
    /// </summary>
    Task<Result<OwnerShopResponse>> UnpublishAsync(string ownerId, int shopId, CancellationToken ct = default);

    /// <summary>
    /// Dükkanı gizleyerek siler. Dönüş: başarıda null, değilse hatanın kendisi.
    /// </summary>
    Task<Error?> DeleteAsync(string ownerId, int shopId, CancellationToken ct = default);
}

/// <summary>
/// Esnaf servisinin gerçeği. Üç repository ister: dükkan (yazma dahil), kategori ve ilçe (yalnız okuma, doğrulama için).
/// Projenin en öğretici sınıfı: sahiplik, doğrulama, slug, durum kuralları hep burada buluşur.
/// </summary>
public sealed class OwnerShopService(
    IRepository<Shop> shops,
    IReadRepository<Category> categories,
    IReadRepository<District> districts) : IOwnerShopService
{
    private static readonly Error ShopNotFound =
        new("shop_not_found", "Dükkan bulunamadı.", ErrorKind.NotFound);

    private static readonly Error ShopSuspended =
        new("shop_suspended", "Bu dükkan yönetici tarafından durduruldu.", ErrorKind.Forbidden);

    /// <summary>
    /// Dükkan oluşturma adımları:
    /// 1) Kategori aktif mi, ilçe var mı? (ValidateReferencesAsync)  2) Mevcut slug'ları çek (SlugsLikeSpec)
    /// 3) Slug.Unique ile benzersiz slug üret  4) Shop nesnesini kur, UpdateDetails ile bilgileri ver  5) AddAsync ile kaydet
    /// 6) Yanıtta ad göstermek için kategori ve ilçe nesnelerini ekle (ek sorgu gerekmez) ve OwnerShopResponse döndür.
    /// </summary>
    public async Task<Result<OwnerShopResponse>> CreateAsync(
        string ownerId, ShopDetailsRequest request, CancellationToken ct = default)
    {
        var checkedRequest = await ValidateReferencesAsync(request, ct);
        if (checkedRequest.Error is not null)
        {
            return checkedRequest.Error;
        }

        var (category, district) = checkedRequest.Value;

        var name = request.Name.Trim();
        var taken = (await shops.ListAsync(new SlugsLikeSpec(Slug.BaseFor(name)), ct)).ToHashSet();

        var shop = new Shop
        {
            OwnerId = ownerId,
            Name = name,
            Slug = Slug.Unique(name, taken)
        };
        shop.UpdateDetails(
            name, Clean(request.Description), Clean(request.Address), Clean(request.Phone),
            Clean(request.WhatsAppNumber), category.Id, district);

        await shops.AddAsync(shop, ct);

        // Both were just loaded, so the response can show their names without another query.
        shop.Category = category;
        shop.District = district;
        return ToResponse(shop);
    }

    /// <summary>
    /// ShopsOfOwnerSpec ile esnafın dükkanlarını getirip cevap şekline çevirir.
    /// </summary>
    public async Task<IReadOnlyList<OwnerShopResponse>> ListAsync(string ownerId, CancellationToken ct = default)
    {
        var owned = await shops.ListAsync(new ShopsOfOwnerSpec(ownerId), ct);
        return owned.Select(ToResponse).ToList();
    }

    /// <summary>
    /// ShopOfOwnerSpec ile arar. Sonuç null ise (yok veya başkasının) shop_not_found döner.
    /// </summary>
    public async Task<Result<OwnerShopResponse>> GetAsync(string ownerId, int shopId, CancellationToken ct = default)
    {
        var shop = await shops.FirstOrDefaultAsync(new ShopOfOwnerSpec(shopId, ownerId), ct);
        return shop is null ? ShopNotFound : ToResponse(shop);
    }

    /// <summary>
    /// 1) Dükkanı sahibiyle getir (yoksa 404)  2) Kategori ve ilçeyi doğrula  3) UpdateDetails  4) UpdateAsync ile kaydet.
    /// Sıra önemli: önce sahiplik, sonra doğrulama; başkasının dükkanı için doğrulama bilgisi bile sızmaz.
    /// </summary>
    public async Task<Result<OwnerShopResponse>> UpdateAsync(
        string ownerId, int shopId, ShopDetailsRequest request, CancellationToken ct = default)
    {
        var shop = await shops.FirstOrDefaultAsync(new ShopOfOwnerSpec(shopId, ownerId), ct);
        if (shop is null)
        {
            return ShopNotFound;
        }

        var checkedRequest = await ValidateReferencesAsync(request, ct);
        if (checkedRequest.Error is not null)
        {
            return checkedRequest.Error;
        }

        var (category, district) = checkedRequest.Value;

        shop.UpdateDetails(
            request.Name.Trim(), Clean(request.Description), Clean(request.Address), Clean(request.Phone),
            Clean(request.WhatsAppNumber), category.Id, district);
        shop.Category = category;
        shop.District = district;

        await shops.UpdateAsync(shop, ct);
        return ToResponse(shop);
    }

    /// <summary>
    /// 1) Dükkanı sahibiyle getir  2) FindWorkingHoursProblem ile haftayı doğrula (hata varsa HİÇBİR ŞEY değişmez)
    /// 3) Her gün için mevcut satırı YERİNDE güncelle, yoksa ekle  4) Kaydet.
    /// Neden sil-yeniden-ekle değil? Aynı (dükkan, gün) için silme ve ekleme aynı kayıtta benzersiz indeksle çakışabilir.
    /// </summary>
    public async Task<Result<OwnerShopResponse>> SetWorkingHoursAsync(
        string ownerId, int shopId, SetWorkingHoursRequest request, CancellationToken ct = default)
    {
        var shop = await shops.FirstOrDefaultAsync(new ShopOfOwnerSpec(shopId, ownerId), ct);
        if (shop is null)
        {
            return ShopNotFound;
        }

        var problem = FindWorkingHoursProblem(request.Days);
        if (problem is not null)
        {
            return new Error("working_hours_invalid", problem, ErrorKind.Validation);
        }

        // Existing rows are changed in place. Deleting and re-adding the same weekday in one save
        // could collide with the unique (ShopId, Day) index.
        foreach (var item in request.Days)
        {
            var row = shop.WorkingHours.SingleOrDefault(w => w.Day == item.Day);
            if (row is null)
            {
                row = new ShopWorkingHour { Day = item.Day };
                shop.WorkingHours.Add(row);
            }

            row.IsClosed = item.IsClosed;
            row.OpensAt = item.IsClosed ? null : item.OpensAt;
            row.ClosesAt = item.IsClosed ? null : item.ClosesAt;
        }

        shop.UpdatedAt = DateTime.UtcNow;
        await shops.UpdateAsync(shop, ct);
        return ToResponse(shop);
    }

    /// <summary>
    /// Kurallar sırayla: dükkan yoksa 404; durdurulmuşsa 403; zaten yayındaysa olduğu gibi döndür (zararsız);
    /// telefon ve WhatsApp ikisi de boşsa shop_incomplete (400); aksi halde Publish() ve kaydet.
    /// </summary>
    public async Task<Result<OwnerShopResponse>> PublishAsync(string ownerId, int shopId, CancellationToken ct = default)
    {
        var shop = await shops.FirstOrDefaultAsync(new ShopOfOwnerSpec(shopId, ownerId), ct);
        if (shop is null)
        {
            return ShopNotFound;
        }

        if (shop.Status == ShopStatus.Suspended)
        {
            return ShopSuspended;
        }

        if (shop.Status == ShopStatus.Published)
        {
            return ToResponse(shop);
        }

        if (string.IsNullOrWhiteSpace(shop.Phone) && string.IsNullOrWhiteSpace(shop.WhatsAppNumber))
        {
            return new Error(
                "shop_incomplete",
                "Yayınlamak için telefon veya WhatsApp numarası girin.",
                ErrorKind.Validation);
        }

        shop.Publish();
        await shops.UpdateAsync(shop, ct);
        return ToResponse(shop);
    }

    /// <summary>
    /// Dükkan yoksa 404; durdurulmuşsa 403; zaten taslaksa olduğu gibi döndür; yayındaysa Unpublish() ve kaydet.
    /// </summary>
    public async Task<Result<OwnerShopResponse>> UnpublishAsync(string ownerId, int shopId, CancellationToken ct = default)
    {
        var shop = await shops.FirstOrDefaultAsync(new ShopOfOwnerSpec(shopId, ownerId), ct);
        if (shop is null)
        {
            return ShopNotFound;
        }

        if (shop.Status == ShopStatus.Suspended)
        {
            return ShopSuspended;
        }

        if (shop.Status == ShopStatus.Draft)
        {
            return ToResponse(shop);
        }

        shop.Unpublish();
        await shops.UpdateAsync(shop, ct);
        return ToResponse(shop);
    }

    /// <summary>
    /// Dükkanı sahibiyle getirir (yoksa 404), SoftDelete() çağırır, kaydeder. Başarıda null döner.
    /// </summary>
    public async Task<Error?> DeleteAsync(string ownerId, int shopId, CancellationToken ct = default)
    {
        var shop = await shops.FirstOrDefaultAsync(new ShopOfOwnerSpec(shopId, ownerId), ct);
        if (shop is null)
        {
            return ShopNotFound;
        }

        shop.SoftDelete();
        await shops.UpdateAsync(shop, ct);
        return null;
    }

    /// <summary>
    /// İstekteki kategori ve ilçenin gerçekten var olduğunu doğrular (kategori ayrıca aktif olmalı).
    /// Başarıda ikisini birlikte döndürür, çağıran tekrar sorgulamaz.
    /// </summary>
    private async Task<Result<(Category Category, District District)>> ValidateReferencesAsync(
        ShopDetailsRequest request, CancellationToken ct)
    {
        var category = await categories.GetByIdAsync(request.CategoryId, ct);
        if (category is not { IsActive: true })
        {
            return new Error("category_invalid", "Kategori geçersiz.", ErrorKind.Validation);
        }

        var district = await districts.GetByIdAsync(request.DistrictId, ct);
        if (district is null)
        {
            return new Error("district_invalid", "İlçe geçersiz.", ErrorKind.Validation);
        }

        return Result<(Category, District)>.Success((category, district));
    }

    /// <summary>
    /// Haftalık saatleri kontrol eder: tam 7 gün ve her gün bir kez; açık günde açılış-kapanış var; kapanış açılıştan sonra.
    /// Sorun varsa açıklayan bir metin döner, yoksa null.
    /// </summary>
    private static string? FindWorkingHoursProblem(IReadOnlyList<WorkingHourItem> days)
    {
        if (days.Count != 7 || days.Select(d => d.Day).Distinct().Count() != 7)
        {
            return "Haftanın yedi gününün her biri tam bir kez gönderilmelidir.";
        }

        foreach (var day in days.Where(d => !d.IsClosed))
        {
            if (day.OpensAt is null || day.ClosesAt is null)
            {
                return $"{day.Day}: açık günler için açılış ve kapanış saati gerekir.";
            }

            if (day.ClosesAt <= day.OpensAt)
            {
                return $"{day.Day}: kapanış saati açılış saatinden sonra olmalıdır.";
            }
        }

        return null;
    }

    /// <summary>
    /// Boş veya sadece boşluk olan metni null yapar, diğerlerinin baş/son boşluğunu keser.
    /// </summary>
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// Shop (veritabanı sınıfı) -> OwnerShopResponse (dışarıya giden şekil). Durum yazıya çevrilir.
    /// </summary>
    internal static OwnerShopResponse ToResponse(Shop shop) => new(
        shop.Id,
        shop.Name,
        shop.Slug,
        shop.Description,
        shop.Address,
        shop.Phone,
        shop.WhatsAppNumber,
        shop.CategoryId,
        shop.Category?.Name ?? string.Empty,
        shop.CityId,
        shop.DistrictId,
        shop.District?.Name ?? string.Empty,
        shop.Status.ToString(),
        shop.CreatedAt,
        shop.UpdatedAt,
        ToWorkingHours(shop));

    /// <summary>
    /// Çalışma saatlerini pazartesi başta, pazar sonda olacak şekilde sıralayıp cevap şekline çevirir (herkese açık sayfa da kullanır).
    /// </summary>
    internal static List<WorkingHourResponse> ToWorkingHours(Shop shop) => shop.WorkingHours
        .OrderBy(w => w.Day == DayOfWeek.Sunday ? 7 : (int)w.Day)
        .Select(w => new WorkingHourResponse(w.Day, w.IsClosed, w.OpensAt, w.ClosesAt))
        .ToList();
}
