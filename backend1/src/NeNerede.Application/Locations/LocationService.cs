using NeNerede.Application.Abstractions;
using NeNerede.Application.Locations.Specifications;
using NeNerede.Domain.Locations;

namespace NeNerede.Application.Locations;

/// <summary>
/// İl ve ilçe listeleme servisinin sözleşmesi. Controller bu arayüzü ister, sınıfı tanımaz.
/// </summary>
public interface ILocationService
{
    /// <summary>
    /// 81 ili plaka sırasıyla döndürür.
    /// </summary>
    Task<IReadOnlyList<CityResponse>> ListCitiesAsync(CancellationToken ct = default);

    /// <summary>
    /// Bir ilin ilçelerini döndürür. İl yoksa null döner (controller bunu 404 yapar), boş liste ile karışmasın diye.
    /// </summary>
    Task<IReadOnlyList<DistrictResponse>?> ListDistrictsAsync(int cityId, CancellationToken ct = default);
}

/// <summary>
/// İl ve ilçe servisinin gerçeği. Veriyi doğrudan veritabanından değil IReadRepository üzerinden alır (yapıcıdan enjekte edilir).
/// </summary>
public sealed class LocationService(
    IReadRepository<City> cities,
    IReadRepository<District> districts) : ILocationService
{
    /// <summary>
    /// CitiesOrderedSpec'i repository'ye verip sonucu döndürür. Akış: CitiesController -> burası -> EfRepository -> SQL Server.
    /// </summary>
    public async Task<IReadOnlyList<CityResponse>> ListCitiesAsync(CancellationToken ct = default)
        => await cities.ListAsync(new CitiesOrderedSpec(), ct);

    /// <summary>
    /// Önce il var mı diye bakar (GetByIdAsync). Yoksa null döner. Varsa DistrictsByCitySpec ile ilçeleri getirir.
    /// Neden önce il kontrolü? Olmayan il için boş liste (200) yerine doğru cevap 404'tür.
    /// </summary>
    public async Task<IReadOnlyList<DistrictResponse>?> ListDistrictsAsync(int cityId, CancellationToken ct = default)
    {
        var city = await cities.GetByIdAsync(cityId, ct);
        if (city is null)
        {
            return null;
        }

        return await districts.ListAsync(new DistrictsByCitySpec(cityId), ct);
    }
}
