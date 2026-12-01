using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NeNerede.Application.Auth;
using NeNerede.Application.Common;
using NeNerede.Domain.Users;
using NeNerede.Infrastructure.Persistence;

namespace NeNerede.Infrastructure.Identity;

/// <summary>
/// Kayıt, giriş, oturum yenileme ve çıkışın gerçeği. UserManager (Identity), AppDbContext (refresh token tablosu), TokenService ve saat ister.
/// </summary>
public sealed class AuthService(
    UserManager<ApplicationUser> users,
    AppDbContext db,
    ITokenService tokens,
    TimeProvider clock,
    IOptions<JwtOptions> jwtOptions) : IAuthService
{
    private static readonly Error InvalidCredentials =
        new("invalid_credentials", "E-posta veya şifre hatalı.", ErrorKind.Unauthorized);

    private static readonly Error LockedOut =
        new("account_locked", "Çok fazla hatalı deneme. Lütfen birkaç dakika sonra tekrar deneyin.", ErrorKind.Locked);

    private static readonly Error InvalidRefreshToken =
        new("invalid_refresh_token", "Oturum süresi doldu. Lütfen tekrar giriş yapın.", ErrorKind.Unauthorized);

    /// <summary>
    /// 1) Rol Customer veya Owner mı? (Admin seçilemez)  2) Kullanıcıyı oluştur (şifre kuralları ve tekrar eden e-posta Identity'de kontrol edilir)
    /// 3) Role ekle  4) Token'ları üret. Hata kodları: invalid_role, email_taken, şifre kuralı kodları.
    /// </summary>
    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (!Roles.SelfService.Contains(request.Role))
        {
            return new Error("invalid_role", "Geçersiz hesap türü.", ErrorKind.Validation);
        }

        var email = request.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };

        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            return MapIdentityErrors(created.Errors);
        }

        var inRole = await users.AddToRoleAsync(user, request.Role);
        if (!inRole.Succeeded)
        {
            await users.DeleteAsync(user);
            return MapIdentityErrors(inRole.Errors);
        }

        return await IssueTokensAsync(user, replacing: null, ct);
    }

    /// <summary>
    /// Kullanıcı yok ve şifre yanlış AYNI cevabı verir (invalid_credentials): saldırgan hangi e-postanın kayıtlı olduğunu öğrenemez.
    /// Yanlış şifre sayılır, 5. denemede hesap 5 dakika kilitlenir (account_locked). Doğruysa sayaç sıfırlanır ve token verilir.
    /// </summary>
    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return InvalidCredentials;
        }

        if (await users.IsLockedOutAsync(user))
        {
            return LockedOut;
        }

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            return await users.IsLockedOutAsync(user) ? LockedOut : InvalidCredentials;
        }

        await users.ResetAccessFailedCountAsync(user);
        return await IssueTokensAsync(user, replacing: null, ct);
    }

    /// <summary>
    /// Refresh token döngüsü: özetle ara; yoksa hata. Daha önce KULLANILMIŞ bir token geri geldiyse çalınmış olabilir,
    /// o kullanıcının TÜM oturumları kapatılır. Süresi dolmuşsa hata. Kullanıcı yok veya kilitliyse hepsi iptal. Aksi halde eskisi iptal edilip yeni çift verilir.
    /// </summary>
    public async Task<Result<AuthResponse>> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is null)
        {
            return InvalidRefreshToken;
        }

        var now = clock.GetUtcNow().UtcDateTime;

        if (stored.RevokedAt is not null)
        {
            // A token that was already used came back. It may have been stolen, so end every session of this user.
            await RevokeAllAsync(stored.UserId, now, ct);
            return InvalidRefreshToken;
        }

        if (stored.ExpiresAt <= now)
        {
            return InvalidRefreshToken;
        }

        var user = await users.FindByIdAsync(stored.UserId);
        if (user is null || await users.IsLockedOutAsync(user))
        {
            await RevokeAllAsync(stored.UserId, now, ct);
            return InvalidRefreshToken;
        }

        return await IssueTokensAsync(user, replacing: stored, ct);
    }

    /// <summary>
    /// Refresh token'ı iptal eder (RevokedAt). Token yoksa veya zaten iptalse sessizce çıkar, tekrar çağrılabilir.
    /// </summary>
    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is { RevokedAt: null })
        {
            stored.RevokedAt = clock.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Kullanıcıyı Id ile bulup UserResponse'a çevirir. Bulunamazsa user_not_found.
    /// </summary>
    public async Task<Result<UserResponse>> GetUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            return new Error("user_not_found", "Kullanıcı bulunamadı.", ErrorKind.NotFound);
        }

        return Result<UserResponse>.Success(ToResponse(user, await users.GetRolesAsync(user)));
    }

    /// <summary>
    /// Yeni access ve refresh token üretir. Refresh token'ın yalnız ÖZETİ veritabanına yazılır.
    /// Yenileme sırasında eski token iptal edilip yenisinin özetiyle işaretlenir (zincir).
    /// </summary>
    private async Task<Result<AuthResponse>> IssueTokensAsync(
        ApplicationUser user, RefreshToken? replacing, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var roles = await users.GetRolesAsync(user);

        var access = tokens.CreateAccessToken(user, roles);
        var refresh = tokens.CreateRefreshToken();
        var refreshExpires = now.AddDays(jwtOptions.Value.RefreshTokenDays);

        if (replacing is not null)
        {
            replacing.RevokedAt = now;
            replacing.ReplacedByTokenHash = refresh.Hash;
        }

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refresh.Hash,
            CreatedAt = now,
            ExpiresAt = refreshExpires
        });
        await db.SaveChangesAsync(ct);

        return Result<AuthResponse>.Success(new AuthResponse(
            access.Value,
            access.ExpiresAt,
            refresh.Value,
            refreshExpires,
            ToResponse(user, roles)));
    }

    /// <summary>
    /// Bir kullanıcının iptal edilmemiş bütün refresh token'larını iptal eder (çalıntı şüphesinde kullanılır).
    /// </summary>
    private async Task RevokeAllAsync(string userId, DateTime now, CancellationToken ct)
    {
        var active = await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null).ToListAsync(ct);
        foreach (var token in active)
        {
            token.RevokedAt = now;
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// ApplicationUser + roller -> UserResponse.
    /// </summary>
    private static UserResponse ToResponse(ApplicationUser user, IList<string> roles)
        => new(user.Id, user.Email ?? string.Empty, user.FullName, roles.ToList());

    /// <summary>
    /// Identity'nin hata listesini bizim Error biçimimize çevirir: tekrar eden e-posta -> email_taken (409), diğerleri doğrulama hatası (400).
    /// </summary>
    private static Error MapIdentityErrors(IEnumerable<IdentityError> errors)
    {
        var list = errors.ToList();

        if (list.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                                  or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return new Error("email_taken", "Bu e-posta ile kayıtlı bir hesap zaten var.", ErrorKind.Conflict);
        }

        var first = list.First();
        return new Error(first.Code, string.Join(" ", list.Select(e => e.Description)), ErrorKind.Validation);
    }
}
