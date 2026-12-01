using NeNerede.Domain.Categories;
using NeNerede.Domain.Common;
using NeNerede.Domain.Locations;

namespace NeNerede.Domain.Shops;

/// <summary>
/// Dükkan: sistemin ana varlığı. Esnaf tarafından kurulur, müşteriler yayındakileri görür.
/// Önemli fikir: durumu değiştiren alanlar (Status, IsDeleted) dışarıdan atanamaz,
/// yalnızca aşağıdaki metotlarla değişir. Böylece kurallar dükkanın içinde kalır, her yere dağılmaz.
/// </summary>
public class Shop : BaseEntity, IAggregateRoot
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? WhatsAppNumber { get; set; }

    /// <summary>Identity user id of the owner. Linked to the user table when authentication is added.</summary>
    public string? OwnerId { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int CityId { get; set; }
    public City? City { get; set; }

    public int DistrictId { get; set; }
    public District? District { get; set; }

    /// <summary>
    /// Yayın durumu. private set: dışarıdan 'shop.Status = Published' yazılamaz, Publish() kullanılır.
    /// </summary>
    public ShopStatus Status { get; private set; } = ShopStatus.Draft;

    /// <summary>
    /// Yumuşak silme işareti. true ise dükkan hiçbir sorguda görünmez (AppDbContext'te filtre var) ama veri durur.
    /// </summary>
    public bool IsDeleted { get; private set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Dükkanı yayına alır (Published). Silinmiş dükkan yayınlanamaz, istisna fırlatır.
    /// Telefon var mı gibi iş kuralları burada değil, servis katmanında kontrol edilir.
    /// </summary>
    public void Publish()
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted shop cannot be published.");
        }

        Status = ShopStatus.Published;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Yönetici dükkanı durdurur (Suspended). Esnaf kendi başına geri alamaz.
    /// Şu an çağıran bir uç yok; yönetici (Admin) sürümünde kullanılacak.
    /// </summary>
    public void Suspend()
    {
        Status = ShopStatus.Suspended;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Dükkanı siler gibi gizler: IsDeleted = true. Kayıt veritabanında durur, slug'ı da dolu kalır.
    /// </summary>
    public void SoftDelete()
    {
        IsDeleted = true;
        UpdatedAt = DateTime.UtcNow;
    }
}
