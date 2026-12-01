using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace NeNerede.Infrastructure.Identity;

/// <summary>
/// appsettings.json'daki 'Jwt' bölümünün tipli hali (Options deseni). Başlangıçta doğrulanır:
/// anahtar 32 karakterden kısaysa uygulama hiç açılmaz.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>Secret used to sign tokens. At least 32 characters. Never commit a real one.</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    [Range(1, 1440)]
    public int AccessTokenMinutes { get; set; } = 15;

    [Range(1, 365)]
    public int RefreshTokenDays { get; set; } = 30;

    /// <summary>
    /// İmza anahtarı metnini, token imzalamak ve doğrulamak için kullanılan anahtar nesnesine çevirir.
    /// </summary>
    public SymmetricSecurityKey CreateSecurityKey() => new(Encoding.UTF8.GetBytes(SigningKey));

    /// <summary>
    /// Gelen token'ın doğrulama kuralları: imza, issuer, audience ve süre geçerli olmalı (30 sn saat farkı toleransı).
    /// Program.cs bunu JwtBearer'a verir. NameClaimType ve RoleClaimType, token içindeki 'name' ve 'role' alanlarını tanıtır.
    /// </summary>
    public TokenValidationParameters ToValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = CreateSecurityKey(),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = "name",
        RoleClaimType = "role"
    };
}
