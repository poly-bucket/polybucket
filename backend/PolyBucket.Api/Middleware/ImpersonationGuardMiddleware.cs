using Microsoft.AspNetCore.Http;
using PolyBucket.Api.Features.Authentication.Impersonation;

namespace PolyBucket.Api.Middleware;

public class ImpersonationGuardMiddleware(RequestDelegate next)
{
    public const string BlockedMessage = "This action is unavailable while you view the site as another user.";

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.FindFirst(ImpersonationClaims.ImpersonatorSubject) != null
            && ImpersonationRestrictedPaths.IsRestricted(context.Request.Method, context.Request.Path))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { message = BlockedMessage });
            return;
        }

        await next(context);
    }
}
