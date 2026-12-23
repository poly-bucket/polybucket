using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Features.Authentication.Authorization;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.SystemSettings.Services;

namespace PolyBucket.Api.Features.Models.CreateModel.Http;

public sealed class RequireModelUploadAuthorizationFilter(
    ISiteModelUploadPolicy uploadPolicy,
    IPermissionService permissionService,
    IEmailVerificationGate emailVerificationGate,
    IApiKeyRequestAuthenticator apiKeyRequestAuthenticator) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var httpContext = context.HttpContext;
        if (McpHttpFallbackRouteMatcher.IsModelCreateRequest(httpContext.Request.Path, httpContext.Request.Method))
        {
            var apiKeyAuth = await apiKeyRequestAuthenticator.TryAuthenticateAsync(
                httpContext,
                httpContext.RequestAborted);
            if (apiKeyAuth.Outcome == ApiKeyRequestAuthenticationOutcome.Failed)
            {
                context.Result = ApiKeyHttpAuthorizationProblems.InvalidApiKey(apiKeyAuth.FailureDetail);
                return;
            }
        }

        var user = httpContext.User;
        if (user.IsApiKeyPrincipal())
        {
            if (!user.HasAllApiKeyPermissionClaims(ApiKeyPrincipalExtensions.ModelUploadHttpPermissions))
            {
                context.Result = new ForbidResult();
                return;
            }
        }

        var userIdClaim = user.FindUserIdClaim();
        Guid? userId = null;
        if (!string.IsNullOrEmpty(userIdClaim) && Guid.TryParse(userIdClaim, out var parsedUserId))
        {
            userId = parsedUserId;
        }

        if (userId.HasValue)
        {
            var hasCreate = await permissionService.HasPermissionAsync(userId.Value, PermissionConstants.MODEL_CREATE);
            if (!hasCreate)
            {
                context.Result = new ForbidResult();
                return;
            }

            if (!await emailVerificationGate.IsSatisfiedAsync(user, httpContext.RequestAborted))
            {
                context.Result = RequireVerifiedEmailAttribute.CreateForbiddenResult();
            }

            return;
        }

        if (!await uploadPolicy.IsAnonymousModelUploadAllowedAsync(httpContext.RequestAborted))
        {
            context.Result = new UnauthorizedObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Sign in required",
                Detail = "Model uploads require a signed-in account on this site."
            });
        }
    }
}