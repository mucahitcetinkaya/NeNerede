using Microsoft.AspNetCore.Mvc;
using NeNerede.Application.Categories;

namespace NeNerede.Api.Controllers;

/// <summary>
/// Kategori ucu (herkese açık).
/// </summary>
[ApiController]
[Route("api/v1/categories")]
public class CategoriesController(ICategoryService categories) : ControllerBase
{
    /// <summary>
    /// GET /api/v1/categories -> aktif kategoriler, ada göre sıralı.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> List(CancellationToken ct)
        => Ok(await categories.ListAsync(ct));
}
