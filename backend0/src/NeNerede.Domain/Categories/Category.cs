using NeNerede.Domain.Common;

namespace NeNerede.Domain.Categories;

/// <summary>
/// Dükkan kategorisi: Berber, Kafe, Terzi...
/// IsActive: kategoriyi silmek yerine pasife alırız, çünkü dükkanlar ona bağlı olabilir.
/// </summary>
public class Category : BaseEntity, IAggregateRoot
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Adı verilen yeni bir kategori nesnesi kurar ve slug'ını addan kendisi üretir.
    /// Neden yapıcı yerine bu metot? Slug'ın her zaman addan tutarlı üretilmesini garanti eder.
    /// </summary>
    public static Category Create(string name) => new()
    {
        Name = name,
        Slug = Common.Slug.From(name)
    };
}
