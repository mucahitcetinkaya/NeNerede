using System.ComponentModel.DataAnnotations;

namespace NeNerede.Application.Shops.Management;

// Validation attributes go on the constructor parameters. ASP.NET Core rejects [property: ...] on records.

/// <summary>
/// Esnafın dükkan oluştururken veya düzenlerken gönderdiği bilgiler. İl gönderilmez, ilçeden bulunur.
/// Alan kuralları (uzunluk, telefon biçimi) burada; bozuksa istek controller'a varmadan 400 olur.
/// </summary>
public sealed record ShopDetailsRequest(
    [Required, StringLength(200, MinimumLength = 2)] string Name,
    [Range(1, int.MaxValue)] int CategoryId,
    [Range(1, int.MaxValue)] int DistrictId,
    [MaxLength(2000)] string? Description,
    [MaxLength(500)] string? Address,
    [RegularExpression(@"^\+?[0-9 ]{10,20}$", ErrorMessage = "Telefon numarası geçersiz.")] string? Phone,
    [RegularExpression(@"^\+?[0-9 ]{10,20}$", ErrorMessage = "WhatsApp numarası geçersiz.")] string? WhatsAppNumber);

/// <summary>
/// Bir günün saati: hangi gün, kapalı mı, açılış ve kapanış. Kapalı günde saatler yok sayılır.
/// </summary>
public sealed record WorkingHourItem(DayOfWeek Day, bool IsClosed, TimeOnly? OpensAt, TimeOnly? ClosesAt);

/// <summary>
/// Haftalık çalışma saati isteği: tam 7 gün, her gün bir kez.
/// </summary>
public sealed record SetWorkingHoursRequest([Required] IReadOnlyList<WorkingHourItem> Days);

/// <summary>
/// Cevapta dönen bir günün saati.
/// </summary>
public sealed record WorkingHourResponse(DayOfWeek Day, bool IsClosed, TimeOnly? OpensAt, TimeOnly? ClosesAt);

/// <summary>
/// Dükkanın sahibine gösterilen hali: taslak dahil, durum, tarihler ve çalışma saatleri ile.
/// </summary>
public sealed record OwnerShopResponse(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? Address,
    string? Phone,
    string? WhatsAppNumber,
    int CategoryId,
    string CategoryName,
    int CityId,
    int DistrictId,
    string DistrictName,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<WorkingHourResponse> WorkingHours);
