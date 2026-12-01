using NeNerede.Domain.Common;

namespace NeNerede.Domain.Locations;

/// <summary>
/// İl (şehir). 81 tane var, açılışta cities.json dosyasından yüklenir.
/// PlateCode plaka kodu (1-81), Districts o ile bağlı ilçeler.
/// </summary>
public class City : BaseEntity, IAggregateRoot
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Turkish licence plate code, 1 to 81.</summary>
    public int PlateCode { get; set; }

    public List<District> Districts { get; set; } = [];
}
