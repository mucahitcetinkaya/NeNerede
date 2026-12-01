using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NeNerede.Api.Common;
using NeNerede.Application.Auth;

namespace NeNerede.Api.Controllers;

/// <summary>
/// Kayıt, giriş, yenileme, çıkış uçları. [EnableRateLimiting(auth)] ile IP başına dakikada sınırlı (parola tahminini yavaşlatır).
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    /// <summary>
    /// POST /api/v1/auth/register -> hesap açar. Başarıda 201 ve token'lar, hatada 400 (geçersiz alan/rol/şifre) veya 409 (e-posta kayıtlı).
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>
    /// POST /api/v1/auth/login -> token'lar. 401 (e-posta veya şifre hatalı) veya 423 (hesap kilitli).
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request, ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>
    /// POST /api/v1/auth/refresh -> refresh token karşılığında yeni token çifti. 401 invalid_refresh_token.
    /// </summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken ct)
    {
        var result = await auth.RefreshAsync(request, ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }

    /// <summary>
    /// POST /api/v1/auth/logout -> refresh token'ı iptal eder. Her durumda 204 (tekrar çağrılabilir).
    /// </summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken ct)
    {
        await auth.LogoutAsync(request, ct);
        return NoContent();
    }
}
