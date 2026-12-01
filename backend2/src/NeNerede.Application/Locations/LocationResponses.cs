namespace NeNerede.Application.Locations;

/// <summary>
/// API'nin il için döndüğü şekil: Id, ad, plaka kodu. Veritabanı sınıfı City doğrudan dışarı verilmez.
/// </summary>
public sealed record CityResponse(int Id, string Name, int PlateCode);

/// <summary>
/// API'nin ilçe için döndüğü şekil: Id, bağlı olduğu ilin Id'si, ad.
/// </summary>
public sealed record DistrictResponse(int Id, int CityId, string Name);
