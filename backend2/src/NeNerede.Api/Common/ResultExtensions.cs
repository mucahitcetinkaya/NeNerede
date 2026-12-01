using Microsoft.AspNetCore.Mvc;
using NeNerede.Application.Common;

namespace NeNerede.Api.Common;

/// <summary>
/// Application katmanının hata türlerini HTTP cevabına çeviren yardımcı.
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Error -> HTTP cevabı. ErrorKind durum koduna çevrilir (Validation 400, Unauthorized 401, Forbidden 403, NotFound 404, Conflict 409, Locked 423),
    /// gövdede standart ProblemDetails ve istemcinin çevirebileceği sabit 'code' alanı döner.
    /// 'this ControllerBase' parametresi bunu bir extension method yapar: controller içinde this.ToProblem(error) diye çağrılır.
    /// </summary>
    public static ObjectResult ToProblem(this ControllerBase controller, Error error)
    {
        var status = error.Kind switch
        {
            ErrorKind.Validation => StatusCodes.Status400BadRequest,
            ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.Locked => StatusCodes.Status423Locked,
            _ => StatusCodes.Status500InternalServerError
        };

        var problem = new ProblemDetails { Status = status, Title = error.Message };
        problem.Extensions["code"] = error.Code;

        return new ObjectResult(problem) { StatusCode = status };
    }
}
