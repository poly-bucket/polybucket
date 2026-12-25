using System.IO;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Features.Mcp.RateLimiting;
using PolyBucket.Api.Settings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp.RateLimiting;

public class McpApiKeyRateLimitMiddlewareTests
{
    private static McpSettings EnabledMcpSettings => new() { Enabled = true, EndpointPath = "/mcp" };

    private static ClaimsPrincipal ApiKeyPrincipal(Guid userId, Guid apiKeyId, int hourly = 1, int daily = 0)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ApiKeyAuthenticationDefaults.ApiKeyIdClaimType, apiKeyId.ToString()),
            new Claim(ApiKeyAuthenticationDefaults.RateLimitPerHourClaimType, hourly.ToString()),
            new Claim(ApiKeyAuthenticationDefaults.RateLimitPerDayClaimType, daily.ToString())
        ],
        ApiKeyAuthenticationDefaults.AuthenticationScheme,
        ClaimTypes.Name,
        ClaimTypes.Role);

        return new ClaimsPrincipal(identity);
    }

    private static DefaultHttpContext BuildContext(
        string path,
        Mock<IAuthenticationService>? authentication = null,
        Mock<IPermissionService>? permission = null)
    {
        var context = new DefaultHttpContext
        {
            Request = { Path = path },
            Response = { Body = new MemoryStream() }
        };

        var services = new ServiceCollection();
        var auth = authentication ?? new Mock<IAuthenticationService>();
        auth.Setup(a => a.AuthenticateAsync(context, ApiKeyAuthenticationDefaults.AuthenticationScheme))
            .ReturnsAsync(AuthenticateResult.NoResult());
        services.AddSingleton(auth.Object);

        var perm = permission ?? new Mock<IPermissionService>();
        services.AddSingleton(perm.Object);
        context.RequestServices = services.BuildServiceProvider();
        return context;
    }

    private static McpApiKeyRateLimitMiddleware CreateMiddleware(
        IApiKeyRateLimitService? rateLimit = null,
        McpSettings? settings = null)
    {
        var limiter = rateLimit ?? new Mock<IApiKeyRateLimitService>().Object;
        return new McpApiKeyRateLimitMiddleware(
            _ => Task.CompletedTask,
            Options.Create(settings ?? EnabledMcpSettings),
            limiter);
    }

    [Fact(DisplayName = "When the path is not MCP, the middleware passes through without rate limiting.")]
    public async Task NonMcpPath_PassesThrough()
    {
        // Arrange
        var limiter = new Mock<IApiKeyRateLimitService>();
        var nextCalled = false;
        var middleware = new McpApiKeyRateLimitMiddleware(
            _ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            Options.Create(EnabledMcpSettings),
            limiter.Object);
        var context = BuildContext("/api/health");

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.ShouldBeTrue();
        limiter.Verify(
            s => s.Check(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>()),
            Times.Never);
    }

    [Fact(DisplayName = "When MCP is disabled in settings, the middleware passes through.")]
    public async Task McpDisabled_PassesThrough()
    {
        // Arrange
        var limiter = new Mock<IApiKeyRateLimitService>();
        var nextCalled = false;
        var middleware = new McpApiKeyRateLimitMiddleware(
            _ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            Options.Create(new McpSettings { Enabled = false, EndpointPath = "/mcp" }),
            limiter.Object);
        var context = BuildContext("/mcp");

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.ShouldBeTrue();
        limiter.Verify(
            s => s.Check(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>()),
            Times.Never);
    }

    [Fact(DisplayName = "When ApiKey authentication succeeds and the limit allows, the middleware calls next.")]
    public async Task McpPath_Allowed_CallsNext()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var apiKeyId = Guid.NewGuid();
        var principal = ApiKeyPrincipal(userId, apiKeyId);
        var authentication = new Mock<IAuthenticationService>();
        var context = BuildContext("/mcp", authentication);
        authentication
            .Setup(a => a.AuthenticateAsync(context, ApiKeyAuthenticationDefaults.AuthenticationScheme))
            .ReturnsAsync(
                AuthenticateResult.Success(
                    new AuthenticationTicket(principal, ApiKeyAuthenticationDefaults.AuthenticationScheme)));

        var limiter = new Mock<IApiKeyRateLimitService>();
        limiter.Setup(s => s.Check(apiKeyId, 1, 0)).Returns(new RateLimitCheckResult(true, null));

        var nextCalled = false;
        var middleware = new McpApiKeyRateLimitMiddleware(
            _ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            Options.Create(EnabledMcpSettings),
            limiter.Object);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.ShouldBeTrue();
        limiter.Verify(s => s.Check(apiKeyId, 1, 0), Times.Once);
    }

    [Fact(DisplayName = "When the per-key limit is exceeded, the middleware returns 429 with Retry-After.")]
    public async Task McpPath_Exceeded_Returns429()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var apiKeyId = Guid.NewGuid();
        var principal = ApiKeyPrincipal(userId, apiKeyId);
        var authentication = new Mock<IAuthenticationService>();
        var context = BuildContext("/mcp", authentication);
        authentication
            .Setup(a => a.AuthenticateAsync(context, ApiKeyAuthenticationDefaults.AuthenticationScheme))
            .ReturnsAsync(
                AuthenticateResult.Success(
                    new AuthenticationTicket(principal, ApiKeyAuthenticationDefaults.AuthenticationScheme)));

        var limiter = new Mock<IApiKeyRateLimitService>();
        limiter.Setup(s => s.Check(apiKeyId, 1, 0))
            .Returns(new RateLimitCheckResult(false, TimeSpan.FromSeconds(30)));

        var nextCalled = false;
        var middleware = new McpApiKeyRateLimitMiddleware(
            _ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            Options.Create(EnabledMcpSettings),
            limiter.Object);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.ShouldBeFalse();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status429TooManyRequests);
        context.Response.Headers.RetryAfter.ToString().ShouldBe("30");
    }

    [Fact(DisplayName = "When ApiKey authentication does not succeed, the middleware skips rate limiting and calls next.")]
    public async Task McpPath_NoApiKeyAuth_SkipsLimiter()
    {
        // Arrange
        var limiter = new Mock<IApiKeyRateLimitService>();
        var nextCalled = false;
        var middleware = new McpApiKeyRateLimitMiddleware(
            _ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            Options.Create(EnabledMcpSettings),
            limiter.Object);
        var context = BuildContext("/mcp");

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.ShouldBeTrue();
        limiter.Verify(
            s => s.Check(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the key owner has rate limit override, the middleware still enforces the key's configured limit.")]
    public async Task McpPath_RateLimitOverride_StillEnforcesPerKeyLimit()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var apiKeyId = Guid.NewGuid();
        var principal = ApiKeyPrincipal(userId, apiKeyId, hourly: 1, daily: 0);
        var authentication = new Mock<IAuthenticationService>();
        var permission = new Mock<IPermissionService>();
        permission
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_RATE_LIMIT_OVERRIDE))
            .ReturnsAsync(true);
        var context = BuildContext("/mcp", authentication, permission);
        authentication
            .Setup(a => a.AuthenticateAsync(context, ApiKeyAuthenticationDefaults.AuthenticationScheme))
            .ReturnsAsync(
                AuthenticateResult.Success(
                    new AuthenticationTicket(principal, ApiKeyAuthenticationDefaults.AuthenticationScheme)));

        var limiter = new Mock<IApiKeyRateLimitService>();
        limiter.Setup(s => s.Check(apiKeyId, 1, 0))
            .Returns(new RateLimitCheckResult(false, TimeSpan.FromSeconds(45)));
        var nextCalled = false;
        var middleware = new McpApiKeyRateLimitMiddleware(
            _ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            },
            Options.Create(EnabledMcpSettings),
            limiter.Object);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.ShouldBeFalse();
        context.Response.StatusCode.ShouldBe(StatusCodes.Status429TooManyRequests);
        limiter.Verify(s => s.Check(apiKeyId, 1, 0), Times.Once);
    }
}