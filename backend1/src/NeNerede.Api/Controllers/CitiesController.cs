using Microsoft.AspNetCore.Mvc;
using NeNerede.Application.Locations;

namespace NeNerede.Api.Controllers;

/// <summary>
/// İl ve ilçe uçları (herkese açık). Controller ince tutulur: isteği alır, servise verir, cevabı döndürür.
/// </summary>
[ApiController]
[Route("api/v1/cities")]
public class CitiesController(ILocationService locations) : ControllerBase
{
    /// <summary>
    /// GET /api/v1/cities -> 81 il, plaka sırasıyla. Mobilde il seçim listesini besler.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CityResponse>>> List(CancellationToken ct)
        => Ok(await locations.ListCitiesAsync(ct));

    /// <summary>
    /// GET /api/v1/cities/{cityId}/districts -> ilin ilçeleri. İl yoksa servis null döner, burada 404'e çevrilir.
    /// </summary>
    [HttpGet("{cityId:int}/districts")]
    public async Task<ActionResult<IReadOnlyList<DistrictResponse>>> ListDistricts(int cityId, CancellationToken ct)
    {
        var districts = await locations.ListDistrictsAsync(cityId, ct);
        return districts is null ? NotFound() : Ok(districts);
    }
}
