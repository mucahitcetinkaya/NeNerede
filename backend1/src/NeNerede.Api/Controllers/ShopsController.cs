using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NeNerede.Application.Common;
using NeNerede.Application.Shops;

namespace NeNerede.Api.Controllers;

/// <summary>
/// Müşteriye açık dükkan uçları: ilçeye göre liste ve slug ile dükkan sayfası. Esnaf işleri OwnerShopsController'dadır.
/// </summary>
[ApiController]
[Route("api/v1/shops")]
public class ShopsController(IShopService shops) : ControllerBase
{
    /// <summary>
    /// GET /api/v1/shops?districtId=&amp;categoryId=&amp;page=&amp;pageSize= -> yayındaki dükkanlar, sayfalı.
    /// districtId ZORUNLU ([BindRequired] ve [Range]): eksikse veya geçersizse istek controller'a girmeden 400 olur.
    /// Aksi halde 'bütün dükkanlar' gibi pahalı ve anlamsız bir sorgu çalışırdı.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ShopSummaryResponse>>> List(
        [FromQuery, BindRequired, Range(1, int.MaxValue)] int districtId,
        [FromQuery] int? categoryId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = ShopService.DefaultPageSize,
        CancellationToken ct = default)
        => Ok(await shops.ListByDistrictAsync(districtId, categoryId, page, pageSize, ct));
}
