using Ardalis.Specification.EntityFrameworkCore;
using NeNerede.Application.Abstractions;
using NeNerede.Domain.Common;

namespace NeNerede.Infrastructure.Persistence;

/// <summary>
/// IRepository ve IReadRepository sözleşmesinin TEK gerçeği, her varlık için aynı sınıf.
/// İşi Ardalis.Specification kütüphanesinin RepositoryBase'i yapar: Specification'ı alır, EF sorgusuna çevirir, SQL'e gönderir.
/// Bu sınıfın gövdesi boş olması normaldir: yeni sorgu için buraya dokunmayız, yeni bir Specification yazarız.
/// </summary>
public class EfRepository<T>(AppDbContext dbContext)
    : RepositoryBase<T>(dbContext), IRepository<T>, IReadRepository<T>
    where T : class, IAggregateRoot
{
}
