using Ardalis.Specification;
using NeNerede.Domain.Locations;

namespace NeNerede.Application.Locations.Specifications;

/// <summary>
/// Sorgu tarifi: bütün illeri plaka koduna göre sıralı ver ve CityResponse şekline çevir.
/// Specification = sorgunun kendi sınıfında yazılmış hali. Çalıştıran: EfRepository.
/// </summary>
public sealed class CitiesOrderedSpec : Specification<City, CityResponse>
{
    /// <summary>
    /// Sorgu burada tanımlanır: OrderBy (sırala), Select (hangi alanlar dönecek). Burada henüz SQL çalışmaz.
    /// </summary>
    public CitiesOrderedSpec()
    {
        Query
            .OrderBy(c => c.PlateCode)
            .Select(c => new CityResponse(c.Id, c.Name, c.PlateCode));
    }
}
