using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NeNerede.Api.Common;
using NeNerede.Application.Shops.Management;
using NeNerede.Domain.Users;

namespace NeNerede.Api.Controllers;

/// <summary>
/// Esnafın dükkan yönetim uçları. [Authorize(Roles = Owner)]: müşteri 403, token'sız 401 alır.
/// Esnaf kimliği HEP token'dan (sub) okunur, istek gövdesinden asla. Başkasının dükkanı 404 verir.
/// </summary>
[ApiController]
[Route("api/v1/owner/shops")]
[Authorize(Roles = Roles.Owner)]
public class OwnerShopsController(IOwnerShopService shops) : ControllerBase
{
    /// <summary>
    /// Token'daki sub claim'i = giriş yapmış esnafın kimliği.
    /// </summary>
    private string OwnerId => User.FindFirstValue("sub")!;

    /// <summary>
    /// GET /api/v1/owner/shops -> esnafın kendi dükkanları (taslaklar dahil).
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OwnerShopResponse>>> List(CancellationToken ct)
        => Ok(await shops.ListAsync(OwnerId, ct));

    /// <summary>
    /// GET /api/v1/owner/shops/{shopId} -> tek dükkan. Başkasınınki 404.
    /// </summary>
    [HttpGet("{shopId:int}")]
    public async Task<ActionResult<OwnerShopResponse>> Get(int shopId, CancellationToken ct)
        => ToAction(await shops.GetAsync(OwnerId, shopId, ct));

    /// <summary>
    /// POST /api/v1/owner/shops -> taslak dükkan oluşturur. Başarıda 201 ve Location başlığı (yeni dükkanın adresi).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<OwnerShopResponse>> Create(ShopDetailsRequest request, CancellationToken ct)
    {
        var result = await shops.CreateAsync(OwnerId, request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { shopId = result.Value.Id }, result.Value)
            : this.ToProblem(result.Error!);
    }

    /// <summary>
    /// PUT /api/v1/owner/shops/{shopId} -> bilgileri günceller. Slug değişmez.
    /// </summary>
    [HttpPut("{shopId:int}")]
    public async Task<ActionResult<OwnerShopResponse>> Update(int shopId, ShopDetailsRequest request, CancellationToken ct)
        => ToAction(await shops.UpdateAsync(OwnerId, shopId, request, ct));

    /// <summary>
    /// PUT /api/v1/owner/shops/{shopId}/working-hours -> haftalık saatler (7 gün birden).
    /// </summary>
    [HttpPut("{shopId:int}/working-hours")]
    public async Task<ActionResult<OwnerShopResponse>> SetWorkingHours(
        int shopId, SetWorkingHoursRequest request, CancellationToken ct)
        => ToAction(await shops.SetWorkingHoursAsync(OwnerId, shopId, request, ct));

    /// <summary>
    /// POST /api/v1/owner/shops/{shopId}/publish -> yayına alır (telefon veya WhatsApp şart).
    /// </summary>
    [HttpPost("{shopId:int}/publish")]
    public async Task<ActionResult<OwnerShopResponse>> Publish(int shopId, CancellationToken ct)
        => ToAction(await shops.PublishAsync(OwnerId, shopId, ct));

    /// <summary>
    /// POST /api/v1/owner/shops/{shopId}/unpublish -> yayından kaldırır (taslak olur).
    /// </summary>
    [HttpPost("{shopId:int}/unpublish")]
    public async Task<ActionResult<OwnerShopResponse>> Unpublish(int shopId, CancellationToken ct)
        => ToAction(await shops.UnpublishAsync(OwnerId, shopId, ct));

    /// <summary>
    /// DELETE /api/v1/owner/shops/{shopId} -> gizleyerek siler, 204.
    /// </summary>
    [HttpDelete("{shopId:int}")]
    public async Task<IActionResult> Delete(int shopId, CancellationToken ct)
    {
        var error = await shops.DeleteAsync(OwnerId, shopId, ct);
        return error is null ? NoContent() : this.ToProblem(error);
    }

    /// <summary>
    /// Servis sonucunu HTTP cevabına çevirir: başarıda 200 + veri, hatada ToProblem.
    /// </summary>
    private ActionResult<OwnerShopResponse> ToAction(NeNerede.Application.Common.Result<OwnerShopResponse> result)
        => result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
}
