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
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Models.CreateModel.Http;
using PolyBucket.Api.Features.SystemSettings.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.CreateModel.Http;

public class RequireModelUploadAuthorizationFilterTests
{
    private readonly Mock<ISiteModelUploadPolicy> _uploadPolicy = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<IEmailVerificationGate> _emailGate = new();
    private readonly Mock<IApiKeyRequestAuthenticator> _apiKeyAuth = new();

    public RequireModelUploadAuthorizationFilterTests()
    {
        _apiKeyAuth
            .Setup(auth => auth.TryAuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiKeyRequestAuthenticationResult.NotAttempted);
        _emailGate
            .Setup(gate => gate.IsSatisfiedAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    [Fact(DisplayName = "When a signed-in user has model.create, the filter sets no result.")]
    public async Task OnAuthorization_UserWithCreatePermission_SetsNoResult()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(service => service.HasPermissionAsync(userId, PermissionConstants.MODEL_CREATE)).ReturnsAsync(true);
        var context = Context(Authenticated(userId), "/api/models", "POST");

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        context.Result.ShouldBeNull();
    }

    [Fact(DisplayName = "When a signed-in user lacks model.create, the filter returns ForbidResult.")]
    public async Task OnAuthorization_UserWithoutCreatePermission_ReturnsForbid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(service => service.HasPermissionAsync(userId, PermissionConstants.MODEL_CREATE)).ReturnsAsync(false);
        var context = Context(Authenticated(userId), "/api/models", "POST");

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        context.Result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When anonymous uploads are off, the filter returns 401 ProblemDetails.")]
    public async Task OnAuthorization_AnonymousUploadOff_Returns401()
    {
        // Arrange
        _uploadPolicy.Setup(policy => policy.IsAnonymousModelUploadAllowedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var context = Context(new ClaimsPrincipal(new ClaimsIdentity()), "/api/models", "POST");

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        var result = context.Result.ShouldBeOfType<UnauthorizedObjectResult>();
        result.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        var problem = result.Value.ShouldBeOfType<ProblemDetails>();
        problem.Title.ShouldBe("Sign in required");
    }

    [Fact(DisplayName = "When an API key principal has write scopes and owner ACL, the filter sets no result.")]
    public async Task OnAuthorization_ApiKeyWithScopes_SetsNoResult()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(service => service.HasPermissionAsync(userId, PermissionConstants.MODEL_CREATE)).ReturnsAsync(true);
        var user = ApiKeyPrincipal(
            userId,
            PermissionConstants.API_WRITE_ACCESS,
            PermissionConstants.MODEL_CREATE,
            PermissionConstants.MODEL_UPLOAD_FILES);
        var context = Context(user, "/api/models", "POST");

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        context.Result.ShouldBeNull();
    }

    [Fact(DisplayName = "When an API key principal lacks model.upload.files on the key, the filter returns ForbidResult.")]
    public async Task OnAuthorization_ApiKeyMissingUploadFilesScope_ReturnsForbid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = ApiKeyPrincipal(
            userId,
            PermissionConstants.API_WRITE_ACCESS,
            PermissionConstants.MODEL_CREATE);
        var context = Context(user, "/api/models", "POST");

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        context.Result.ShouldBeOfType<ForbidResult>();
        _permissions.Verify(service => service.HasPermissionAsync(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When model create receives an invalid API key, the filter returns 401 even if anonymous uploads are on.")]
    public async Task OnAuthorization_InvalidApiKeyOnCreate_Returns401()
    {
        // Arrange
        _uploadPolicy.Setup(policy => policy.IsAnonymousModelUploadAllowedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _apiKeyAuth
            .Setup(auth => auth.TryAuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiKeyRequestAuthenticationResult.Failed("Invalid API key."));

        var context = Context(new ClaimsPrincipal(new ClaimsIdentity()), "/api/models", "POST");

        // Act
        await Create().OnAuthorizationAsync(context);

        // Assert
        var result = context.Result.ShouldBeOfType<UnauthorizedObjectResult>();
        result.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        var problem = result.Value.ShouldBeOfType<ProblemDetails>();
        problem.Title.ShouldBe("Invalid API key");
    }

    private RequireModelUploadAuthorizationFilter Create() =>
        new(_uploadPolicy.Object, _permissions.Object, _emailGate.Object, _apiKeyAuth.Object);

    private static AuthorizationFilterContext Context(ClaimsPrincipal user, string path, string method)
    {
        var httpContext = new DefaultHttpContext { User = user };
        httpContext.Request.Path = path;
        httpContext.Request.Method = method;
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