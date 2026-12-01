namespace NeNerede.Domain.Common;

/// <summary>
/// Veritabanında satırı olan her varlığın (şehir, ilçe, kategori, dükkan) atası.
/// Ortak olan tek şey Id: tablonun birincil anahtarı (EF Core bunu kendisi artırır).
/// Abstract olduğu için tek başına nesnesi yaratılmaz, sadece miras alınır.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
}

/// <summary>
/// Boş bir etiket arayüzü: 'Bu varlık repository ile yüklenip kaydedilebilir' demenin yolu.
/// IRepository ve IReadRepository yalnızca bu etiketi taşıyan sınıflarla çalışır,
/// böylece yanlışlıkla her sınıf için repository açılmaz.
/// Not: ShopWorkingHour gibi bir ana varlığın PARÇASI olan sınıflar bu etiketi taşımaz.
/// </summary>
public interface IAggregateRoot
{
}
