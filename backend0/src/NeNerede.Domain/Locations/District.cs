using NeNerede.Domain.Common;

namespace NeNerede.Domain.Locations;

/// <summary>
/// İlçe. Her ilçe tek bir ile bağlıdır (CityId).
/// Dükkanlar il yerine ilçeye göre listelenir ('Ümraniye'deki berberler').
/// </summary>
public class District : BaseEntity, IAggregateRoot
{
    public string Name { get; set; } = string.Empty;

    public int CityId { get; set; }
    public City? City { get; set; }
}
