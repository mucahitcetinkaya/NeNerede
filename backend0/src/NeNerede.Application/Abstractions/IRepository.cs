using Ardalis.Specification;
using NeNerede.Domain.Common;

namespace NeNerede.Application.Abstractions;

/// <summary>
/// Bir varlığı okuma VE yazma sözleşmesi (ekle, güncelle, sil, sorgula).
/// Application katmanı yalnız bu arayüzü bilir; gerçeği Infrastructure'daki EfRepository'dir.
/// Sorgular metot olarak değil Specification nesnesi olarak verilir, bu yüzden arayüz yeni sorgu için büyümez.
/// </summary>
public interface IRepository<T> : IRepositoryBase<T> where T : class, IAggregateRoot
{
}

/// <summary>
/// Yalnızca okuma sözleşmesi. Sadece sorgulayan servisler (liste, detay) bunu ister,
/// böylece yanlışlıkla veri yazmaları derleme zamanında engellenir.
/// </summary>
public interface IReadRepository<T> : IReadRepositoryBase<T> where T : class, IAggregateRoot
{
}
