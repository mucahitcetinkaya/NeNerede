using System.ComponentModel.DataAnnotations;

namespace NeNerede.Application.Auth;

// Validation attributes go on the constructor parameters. ASP.NET Core rejects [property: ...] on records.

/// <summary>
/// Kayıt isteği. Doğrulama kuralları ([Required], [EmailAddress]...) yapıcı parametrelerinin üstündedir;
/// ASP.NET Core bu kuralları controller'a girmeden uygular (hatalıysa 400).
/// </summary>
public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(8), MaxLength(100)] string Password,
    [Required, MaxLength(100)] string FullName,
    [Required] string Role);

/// <summary>
/// Giriş isteği: e-posta ve şifre.
/// </summary>
public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(100)] string Password);

/// <summary>
/// Oturum yenileme isteği: elimizdeki refresh token.
/// </summary>
public sealed record RefreshRequest([Required] string RefreshToken);

/// <summary>
/// Çıkış isteği: iptal edilecek refresh token.
/// </summary>
public sealed record LogoutRequest([Required] string RefreshToken);

/// <summary>
/// Kullanıcının dışarıya gösterilen hali: Id, e-posta, ad, roller. Şifre özeti gibi alanlar burada YOK.
/// </summary>
public sealed record UserResponse(string Id, string Email, string FullName, IReadOnlyList<string> Roles);

/// <summary>
/// Giriş/kayıt/yenileme cevabı: 15 dakikalık access token, 30 günlük refresh token, bitiş zamanları ve kullanıcı.
/// </summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    UserResponse User);
