using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NeNerede.Api.Common;
using NeNerede.Application.Auth;

namespace NeNerede.Api.Controllers;

/// <summary>
/// Giriş yapmış kullanıcının kendisi. [Authorize]: token yoksa veya geçersizse 401, controller'a hiç girilmez.
/// </summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
public class MeController(IAuthService auth) : ControllerBase
{
    /// <summary>
    /// GET /api/v1/me -> token'daki 'sub' (kullanıcı Id) okunur, kullanıcı getirilir.
    /// MapInboundClaims kapalı olduğu için claim adı 'sub' olarak kalır.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<UserResponse>> Get(CancellationToken ct)
    {
        // The token's "sub" claim is the user id. Inbound claim mapping is off, so the name stays "sub".
        var userId = User.FindFirstValue("sub");
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await auth.GetUserAsync(userId, ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error!);
    }
}
