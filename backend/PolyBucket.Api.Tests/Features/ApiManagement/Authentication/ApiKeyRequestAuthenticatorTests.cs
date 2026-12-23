using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using Shouldly;
using System.Security.Claims;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.Authentication;

public class ApiKeyRequestAuthenticatorTests
{
    [Fact(DisplayName = "When no API key credential is present, TryAuthenticateAsync returns NotAttempted.")]
    public async Task TryAuthenticate_NoCredential_ReturnsNotAttempted()
    {
        // Arrange
        var context = new DefaultHttpContext();
        var authenticator = new ApiKeyRequestAuthenticator();

        // Act
        var result = await authenticator.TryAuthenticateAsync(context);

        // Assert
        result.Outcome.ShouldBe(ApiKeyRequestAuthenticationOutcome.NotAttempted);
    }

    [Fact(DisplayName = "When a JWT Bearer token is present, TryAuthenticateAsync returns NotAttempted.")]
    public async Task TryAuthenticate_JwtBearer_ReturnsNotAttempted()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer eyJhbGciOiJIUzI1NiJ9.payload";
        var authenticator = new ApiKeyRequestAuthenticator();

        // Act
        var result = await authenticator.TryAuthenticateAsync(context);

        // Assert
        result.Outcome.ShouldBe(ApiKeyRequestAuthenticationOutcome.NotAttempted);
    }

    [Fact(DisplayName = "When the ApiKey scheme succeeds, TryAuthenticateAsync sets User and returns Succeeded.")]
    public async Task TryAuthenticate_ValidApiKey_SetsUser()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, ownerId.ToString()),
            new Claim(ApiKeyAuthenticationDefaults.ApiKeyIdClaimType, Guid.NewGuid().ToString())
        ],
        ApiKeyAuthenticationDefaults.AuthenticationScheme));

        var context = new DefaultHttpContext();
        context.Request.Headers["X-API-Key"] = "pb_test.secret";
        context.RequestServices = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(new StubAuthenticationService(
                AuthenticateResult.Success(new AuthenticationTicket(principal, ApiKeyAuthenticationDefaults.AuthenticationScheme)),
                AuthenticateResult.Fail("Invalid API key.")))
            .BuildServiceProvider();

        var authenticator = new ApiKeyRequestAuthenticator();

        // Act
        var result = await authenticator.TryAuthenticateAsync(context);

        // Assert
        result.Outcome.ShouldBe(ApiKeyRequestAuthenticationOutcome.Succeeded);
        context.User.FindFirst(ClaimTypes.NameIdentifier)!.Value.ShouldBe(ownerId.ToString());
    }

    [Fact(DisplayName = "When the ApiKey scheme fails, TryAuthenticateAsync returns Failed.")]
    public async Task TryAuthenticate_InvalidApiKey_ReturnsFailed()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-API-Key"] = "pb_bad.secret";
        context.RequestServices = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(new StubAuthenticationService(
                AuthenticateResult.Fail("Invalid API key."),
                AuthenticateResult.Fail("Invalid API key.")))
            .BuildServiceProvider();

        var authenticator = new ApiKeyRequestAuthenticator();

        // Act
        var result = await authenticator.TryAuthenticateAsync(context);

        // Assert
        result.Outcome.ShouldBe(ApiKeyRequestAuthenticationOutcome.Failed);
    }

    private sealed class StubAuthenticationService(
        AuthenticateResult apiKeyResult,
        AuthenticateResult defaultResult) : IAuthenticationService
    {
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
        {
            if (string.Equals(scheme, ApiKeyAuthenticationDefaults.AuthenticationScheme, StringComparison.Ordinal))
            {
                return Task.FromResult(apiKeyResult);
            }

            return Task.FromResult(defaultResult);
        }

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;
    }
}