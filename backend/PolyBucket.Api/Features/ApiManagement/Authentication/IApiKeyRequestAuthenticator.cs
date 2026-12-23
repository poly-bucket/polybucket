namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public interface IApiKeyRequestAuthenticator
{
    Task<ApiKeyRequestAuthenticationResult> TryAuthenticateAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default);
}