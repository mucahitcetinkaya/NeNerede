using Ardalis.Specification;
using NeNerede.Domain.Locations;

namespace NeNerede.Application.Locations.Specifications;

/// <summary>
/// Sorgu tarifi: verilen ilin ilçelerini ada göre sıralı ver.
/// </summary>
public sealed class DistrictsByCitySpec : Specification<District, DistrictResponse>
{
    /// <summary>
    /// cityId: hangi ilin ilçeleri. Where süzer, OrderBy sıralar, Select şekli çevirir.
    /// </summary>
    public DistrictsByCitySpec(int cityId)
    {
        Query
            .Where(d => d.CityId == cityId)
            .OrderBy(d => d.Name)
            .Select(d => new DistrictResponse(d.Id, d.CityId, d.Name));
    }
}
