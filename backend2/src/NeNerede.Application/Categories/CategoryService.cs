using Ardalis.Specification;
using NeNerede.Application.Abstractions;
using NeNerede.Domain.Categories;

namespace NeNerede.Application.Categories;

/// <summary>
/// API'nin kategori için döndüğü şekil: Id, ad, slug.
/// </summary>
public sealed record CategoryResponse(int Id, string Name, string Slug);

/// <summary>
/// Sorgu tarifi: yalnız aktif kategoriler, ada göre sıralı. Pasife alınan kategori listede görünmez.
/// </summary>
public sealed class ActiveCategoriesSpec : Specification<Category, CategoryResponse>
{
    public ActiveCategoriesSpec()
    {
        Query
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Slug));
    }
}

/// <summary>
/// Kategori listeleme servisinin sözleşmesi.
/// </summary>
public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken ct = default);
}

/// <summary>
/// Kategori servisinin gerçeği: repository'den aktif kategorileri alır.
/// </summary>
public sealed class CategoryService(IReadRepository<Category> categories) : ICategoryService
{
    /// <summary>
    /// ActiveCategoriesSpec ile aktif kategorileri getirir. Mobilde kategori seçim listesini bu besler.
    /// </summary>
    public async Task<IReadOnlyList<CategoryResponse>> ListAsync(CancellationToken ct = default)
        => await categories.ListAsync(new ActiveCategoriesSpec(), ct);
}
