using Microsoft.AspNetCore.Builder;

namespace PolyBucket.Api.Middleware;

public static class MiddlewareExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder app)
    {
        return app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
    }

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        return app.UseMiddleware<SecurityHeadersMiddleware>();
    }

    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RequestLoggingMiddleware>();
    }

    public static IApplicationBuilder UsePrivateSiteAccess(this IApplicationBuilder app)
    {
        return app.UseMiddleware<PrivateSiteAccessMiddleware>();
    }

    public static IApplicationBuilder UsePrivateSiteFilesAccess(this IApplicationBuilder app)
    {
        return app.UseMiddleware<PrivateSiteFilesAccessMiddleware>();
    }

    public static IApplicationBuilder UseImpersonationGuard(this IApplicationBuilder app)
    {
        return app.UseMiddleware<ImpersonationGuardMiddleware>();
    }
}