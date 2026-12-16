using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace PolyBucket.Api.Common.Http;

public static class ForbiddenObjectResult
{
    public static ObjectResult FromMessage(string? message) =>
        new(new { message }) { StatusCode = StatusCodes.Status403Forbidden };
}
