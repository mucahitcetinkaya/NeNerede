namespace NeNerede.Infrastructure.Identity;

/// <summary>
/// Yeni access token almak için kullanılan uzun ömürlü bilet. Veritabanında düz metin DEĞİL yalnızca SHA-256 özeti tutulur,
/// böylece veritabanı sızsa bile token'lar kullanılamaz.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    /// <summary>SHA-256 of the token, as 64 hex characters.</summary>
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    /// <summary>Hash of the token that replaced this one when it was used.</summary>
    public string? ReplacedByTokenHash { get; set; }

    /// <summary>
    /// İptal edilmemiş ve süresi dolmamışsa true.
    /// </summary>
    public bool IsActive(DateTime now) => RevokedAt is null && ExpiresAt > now;
}
