namespace NeNerede.Application.Shops;

/// <summary>
/// Dükkan LİSTESİNDEKİ bir satır: müşteri 'Ümraniye'deki berberler' listesinde bunu görür.
/// Kategori ve ilçe adı hazır gelir, mobil ayrıca sorgu atmak zorunda kalmaz.
/// </summary>
public sealed record ShopSummaryResponse(
    int Id,
    string Name,
    string Slug,
    string? Address,
    string? Phone,
    string? WhatsAppNumber,
    string CategoryName,
    string DistrictName);

/// <summary>
/// Herkese açık dükkan sayfası (QR kodun açtığı sayfa): iletişim, adres, il/ilçe/kategori adı ve çalışma saatleri.
/// </summary>
public sealed record ShopDetailResponse(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? Address,
    string? Phone,
    string? WhatsAppNumber,
    string CategoryName,
    string CityName,
    string DistrictName,
    IReadOnlyList<NeNerede.Application.Shops.Management.WorkingHourResponse> WorkingHours);
