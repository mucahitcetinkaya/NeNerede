namespace NeNerede.Application.Common;

/// <summary>
/// Sayfalanmış liste cevabı: Items (bu sayfanın kayıtları), Total (tüm kayıt sayısı), Page ve PageSize.
/// Mobil uygulama 'daha fazla yükle' için Total'a bakar.
/// </summary>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
