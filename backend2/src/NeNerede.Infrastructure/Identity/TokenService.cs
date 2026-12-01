using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace NeNerede.Infrastructure.Identity;

/// <summary>
/// Üretilen access token metni ve bitiş zamanı.
/// </summary>
public sealed record AccessToken(string Value, DateTime ExpiresAt);

/// <summary>
/// Üretilen refresh token (istemciye verilir) ve özeti (veritabanına yazılır).
/// </summary>
public sealed record NewRefreshToken(string Value, string Hash);

/// <summary>
/// Token üretme sözleşmesi. AuthService buna dayanır, testte saat değiştirilerek denenebilir.
/// </summary>
public interface ITokenService
{
    AccessToken CreateAccessToken(ApplicationUser user, IEnumerable<string> roles);

    NewRefreshToken CreateRefreshToken();

    string HashRefreshToken(string token);
}

/// <summary>
/// JWT access token ve refresh token üretir.
/// </summary>
public sealed class TokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    private readonly JwtOptions _options = options.Value;
    private readonly JsonWebTokenHandler _handler = new();

    /// <summary>
    /// 15 dakikalık JWT üretir. İçinde: sub (kullanıcı Id), email, name, jti (benzersiz kimlik), her rol için role.
    /// HS256 ile imzalanır: sunucu imzayı doğrulayınca veritabanına bakmadan kim olduğunu bilir.
    /// </summary>
    public AccessToken CreateAccessToken(ApplicationUser user, IEnumerable<string> roles)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new("name", user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        claims.AddRange(roles.Select(role => new Claim("role", role)));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(_options.CreateSecurityKey(), SecurityAlgorithms.HmacSha256)
        };

        return new AccessToken(_handler.CreateToken(descriptor), expires);
    }

    /// <summary>
    /// 64 rastgele bayttan tahmin edilemez bir refresh token üretir ve özetini hesaplar.
    /// </summary>
    public NewRefreshToken CreateRefreshToken()
    {
        var value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(64));
        return new NewRefreshToken(value, HashRefreshToken(value));
    }

    /// <summary>
    /// Token'ın SHA-256 özetini (64 hane) verir. Veritabanında arama ve saklama hep bu özetle yapılır.
    /// </summary>
    public string HashRefreshToken(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
