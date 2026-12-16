using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Files.Http;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.Http;

public class RequireModelDownloadAuthorizationFilterTests
{
    private readonly Mock<ISiteModelDownloadPolicy> _policy = new();
    private readonly Mock<IPermissionService> _permissions = new();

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

    private RequireModelDownloadAuthorizationFilter Create() =>
        new(_policy.Object, _permissions.Object);

    private void DownloadsEnabled()
    {
        _policy.Setup(policy => policy.AreModelDownloadsEnabledAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    private static AuthorizationFilterContext Context(ClaimsPrincipal user)
    {
        var httpContext = new DefaultHttpContext { User = user };
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        return new AuthorizationFilterContext(actionContext, []);
    }

    private static ClaimsPrincipal Authenticated(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
}
