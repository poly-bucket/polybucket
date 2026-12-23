using Microsoft.AspNetCore.Authentication;

namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public sealed class ApiKeyRequestAuthenticator : IApiKeyRequestAuthenticator
{
    public async Task<ApiKeyRequestAuthenticationResult> TryAuthenticateAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        if (!ApiKeyRequestCredentialResolver.HasApiKeyCredential(httpContext.Request))
        {
            return ApiKeyRequestAuthenticationResult.NotAttempted;
        }

        var authenticateResult = await httpContext.AuthenticateAsync(ApiKeyAuthenticationDefaults.AuthenticationScheme);
        if (authenticateResult.Succeeded && authenticateResult.Principal is not null)
        {
            httpContext.User = authenticateResult.Principal;
            return ApiKeyRequestAuthenticationResult.Succeeded;
        }

        var detail = authenticateResult.Failure?.Message ?? "Invalid API key.";
        return ApiKeyRequestAuthenticationResult.Failed(detail);
    }
}