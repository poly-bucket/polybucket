using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Features.Files.Http;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.Http;

public class RequireModelDownloadAuthorizationFilterTests
{
    private readonly Mock<ISiteModelDownloadPolicy> _policy = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<IApiKeyRequestAuthenticator> _apiKeyAuth = new();

    public RequireModelDownloadAuthorizationFilterTests()
    {
        _apiKeyAuth
            .Setup(auth => auth.TryAuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiKeyRequestAuthenticationResult.NotAttempted);
    }

    [Fact(DisplayName = "When downloads are disabled, the filter returns 403 ProblemDetails and does not check permission.")]
    public async Task OnAuthorization_WhenDownloadsDisabled_Returns403()
    {
        // Arrange
        _policy.Setup(policy => policy.AreModelDownloadsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var userId = Guid.NewGuid();
        var context = Context(Authenticated(userId));
        var filter = Create();

        // Act
        await filter.OnAuthorizationAsync(context);

        // Assert
        var result = context.Result.ShouldBeOfType<ObjectResult>();
        result.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        var problem = result.Value.ShouldBeOfType<ProblemDetails>();
        problem.Title.ShouldBe("Downloads disabled");
        problem.Status.ShouldBe(StatusCodes.Status403Forbidden);
        _permissions.Verify(service => service.HasPermissionAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When a signed-in user lacks model.download, the filter returns ForbidResult.")]
    public async Task OnAuthorization_WhenUserLacksDownloadPermission_ReturnsForbid()
    {
        // Arrange
        DownloadsEnabled();
        var userId = Guid.NewGuid();
        _permissions.Setup(service => service.HasPermissionAsync(userId, PermissionConstants.MODEL_DOWNLOAD)).ReturnsAsync(false);
        var context = Context(Authenticated(userId));

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        context.Result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When a signed-in user has model.download, the filter sets no result.")]
    public async Task OnAuthorization_WhenUserHasDownloadPermission_SetsNoResult()
    {
        // Arrange
        DownloadsEnabled();
        var userId = Guid.NewGuid();
        _permissions.Setup(service => service.HasPermissionAsync(userId, PermissionConstants.MODEL_DOWNLOAD)).ReturnsAsync(true);
        var context = Context(Authenticated(userId));

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        context.Result.ShouldBeNull();
    }

    [Fact(DisplayName = "When anonymous downloads are off, the filter returns 401 ProblemDetails.")]
    public async Task OnAuthorization_WhenAnonymousDownloadsAreOff_Returns401()
    {
        // Arrange
        DownloadsEnabled();
        _policy.Setup(policy => policy.IsAnonymousModelDownloadAllowedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var context = Context(new ClaimsPrincipal(new ClaimsIdentity()));

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        var result = context.Result.ShouldBeOfType<UnauthorizedObjectResult>();
        result.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        var problem = result.Value.ShouldBeOfType<ProblemDetails>();
        problem.Title.ShouldBe("Sign in required");
        problem.Status.ShouldBe(StatusCodes.Status401Unauthorized);
    }

    [Fact(DisplayName = "When anonymous downloads are on, the filter sets no result.")]
    public async Task OnAuthorization_WhenAnonymousDownloadsAreOn_SetsNoResult()
    {
        // Arrange
        DownloadsEnabled();
        _policy.Setup(policy => policy.IsAnonymousModelDownloadAllowedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var context = Context(new ClaimsPrincipal(new ClaimsIdentity()));

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        context.Result.ShouldBeNull();
    }

    [Fact(DisplayName = "When the user id is not a GUID, the filter uses the anonymous branch.")]
    public async Task OnAuthorization_WhenUserIdIsNotAGuid_UsesAnonymousBranch()
    {
        // Arrange
        DownloadsEnabled();
        _policy.Setup(policy => policy.IsAnonymousModelDownloadAllowedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _permissions.Setup(service => service.HasPermissionAsync(It.IsAny<Guid>(), It.IsAny<string>())).ReturnsAsync(false);
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
            "Test"));
        var context = Context(user);

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        var result = context.Result.ShouldBeOfType<UnauthorizedObjectResult>();
        result.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        _permissions.Verify(service => service.HasPermissionAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When an API key principal has download scopes and owner ACL, the filter sets no result.")]
    public async Task OnAuthorization_ApiKeyWithScopes_SetsNoResult()
    {
        // Arrange
        DownloadsEnabled();
        var userId = Guid.NewGuid();
        _permissions.Setup(service => service.HasPermissionAsync(userId, PermissionConstants.MODEL_DOWNLOAD)).ReturnsAsync(true);
        var user = ApiKeyPrincipal(userId,
            PermissionConstants.API_READ_ACCESS,
            PermissionConstants.MODEL_DOWNLOAD);
        var context = Context(user);

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        context.Result.ShouldBeNull();
    }

    [Fact(DisplayName = "When an API key principal lacks model.download on the key, the filter returns ForbidResult.")]
    public async Task OnAuthorization_ApiKeyMissingDownloadScope_ReturnsForbid()
    {
        // Arrange
        DownloadsEnabled();
        var userId = Guid.NewGuid();
        var user = ApiKeyPrincipal(userId, PermissionConstants.API_READ_ACCESS);
        var context = Context(user);

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        context.Result.ShouldBeOfType<ForbidResult>();
        _permissions.Verify(service => service.HasPermissionAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When a model ZIP download receives an invalid API key, the filter returns 401 even if anonymous downloads are on.")]
    public async Task OnAuthorization_InvalidApiKeyOnZipDownload_Returns401()
    {
        // Arrange
        DownloadsEnabled();
        _policy.Setup(policy => policy.IsAnonymousModelDownloadAllowedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _apiKeyAuth
            .Setup(auth => auth.TryAuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiKeyRequestAuthenticationResult.Failed("Invalid API key."));

        var modelId = Guid.NewGuid();
        var context = Context(new ClaimsPrincipal(new ClaimsIdentity()), $"/api/models/{modelId}/download");

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        var result = context.Result.ShouldBeOfType<UnauthorizedObjectResult>();
        result.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        var problem = result.Value.ShouldBeOfType<ProblemDetails>();
        problem.Title.ShouldBe("Invalid API key");
    }

    private RequireModelDownloadAuthorizationFilter Create() =>
        new(_policy.Object, _permissions.Object, _apiKeyAuth.Object);

    private void DownloadsEnabled()
    {
        _policy.Setup(policy => policy.AreModelDownloadsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    private static AuthorizationFilterContext Context(ClaimsPrincipal user, string? path = null)
    {
        var httpContext = new DefaultHttpContext { User = user };
        if (!string.IsNullOrEmpty(path))
        {
            httpContext.Request.Path = path;
        }

        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        return new AuthorizationFilterContext(actionContext, []);
    }

    private static ClaimsPrincipal Authenticated(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));

    private static ClaimsPrincipal ApiKeyPrincipal(Guid userId, params string[] keyPermissions)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ApiKeyAuthenticationDefaults.ApiKeyIdClaimType, Guid.NewGuid().ToString())
        };

        foreach (var permission in keyPermissions)
        {
            claims.Add(new Claim(ApiKeyAuthenticationDefaults.PermissionClaimType, permission));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, ApiKeyAuthenticationDefaults.AuthenticationScheme));
    }
}