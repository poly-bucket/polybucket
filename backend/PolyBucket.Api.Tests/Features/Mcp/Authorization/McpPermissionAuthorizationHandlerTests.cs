using Microsoft.AspNetCore.Authorization;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Features.Mcp.Authorization;
using Shouldly;
using System.Security.Claims;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp.Authorization;

public class McpPermissionAuthorizationHandlerTests
{
    private readonly Mock<IPermissionService> _permissionService = new();

    [Fact(DisplayName = "When key and user lack permission, the handler does not succeed.")]
    public async Task Handle_MissingPermission_Fails()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = new McpPermissionAuthorizationHandler(_permissionService.Object);
        var requirement = new McpPermissionRequirement(PermissionConstants.API_READ_ACCESS);
        var context = new AuthorizationHandlerContext(
            [requirement],
            ApiKeyPrincipal(userId, PermissionConstants.API_WRITE_ACCESS),
            null);

        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_READ_ACCESS))
            .ReturnsAsync(true);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "When key and user have permission, the handler succeeds.")]
    public async Task Handle_Allowed_Succeeds()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = new McpPermissionAuthorizationHandler(_permissionService.Object);
        var requirement = new McpPermissionRequirement(PermissionConstants.API_READ_ACCESS);
        var context = new AuthorizationHandlerContext(
            [requirement],
            ApiKeyPrincipal(userId, PermissionConstants.API_READ_ACCESS),
            null);

        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_READ_ACCESS))
            .ReturnsAsync(true);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "When API key has no permission claims but owner has permission, the handler does not succeed.")]
    public async Task Handle_ApiKeyEmptyClaims_OwnerHasPermission_Fails()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = new McpPermissionAuthorizationHandler(_permissionService.Object);
        var requirement = new McpPermissionRequirement(PermissionConstants.API_READ_ACCESS);
        var context = new AuthorizationHandlerContext(
            [requirement],
            ApiKeyPrincipal(userId),
            null);

        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_READ_ACCESS))
            .ReturnsAsync(true);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "When API key has no claims and requirement is upload permissions, the handler does not succeed.")]
    public async Task Handle_ApiKeyEmptyClaims_UploadRequirement_OwnerAdmin_Fails()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = new McpPermissionAuthorizationHandler(_permissionService.Object);
        var requirement = new McpPermissionRequirement(
            PermissionConstants.API_WRITE_ACCESS,
            PermissionConstants.MODEL_CREATE,
            PermissionConstants.MODEL_UPLOAD_FILES);
        var context = new AuthorizationHandlerContext(
            [requirement],
            ApiKeyPrincipal(userId),
            null);

        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_WRITE_ACCESS))
            .ReturnsAsync(true);
        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.MODEL_CREATE))
            .ReturnsAsync(true);
        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.MODEL_UPLOAD_FILES))
            .ReturnsAsync(true);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "When key has permission but owner lacks it, the handler does not succeed.")]
    public async Task Handle_KeyHasPermission_OwnerLacks_Fails()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = new McpPermissionAuthorizationHandler(_permissionService.Object);
        var requirement = new McpPermissionRequirement(PermissionConstants.API_READ_ACCESS);
        var context = new AuthorizationHandlerContext(
            [requirement],
            ApiKeyPrincipal(userId, PermissionConstants.API_READ_ACCESS),
            null);

        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_READ_ACCESS))
            .ReturnsAsync(false);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "When principal is not API key and owner has permission, the handler succeeds without key claims.")]
    public async Task Handle_NonApiKey_OwnerHasPermission_Succeeds()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = new McpPermissionAuthorizationHandler(_permissionService.Object);
        var requirement = new McpPermissionRequirement(PermissionConstants.API_READ_ACCESS);
        var context = new AuthorizationHandlerContext(
            [requirement],
            new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
                "Bearer")),
            null);

        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_READ_ACCESS))
            .ReturnsAsync(true);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "When requirement has no permissions, the handler succeeds.")]
    public async Task Handle_EmptyRequirement_Succeeds()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = new McpPermissionAuthorizationHandler(_permissionService.Object);
        var requirement = new McpPermissionRequirement();
        var context = new AuthorizationHandlerContext(
            [requirement],
            ApiKeyPrincipal(userId),
            null);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.ShouldBeTrue();
        _permissionService.VerifyNoOtherCalls();
    }

    private static ClaimsPrincipal ApiKeyPrincipal(Guid userId, params string[] permissions)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.AuthenticationMethod, ApiKeyAuthenticationDefaults.AuthenticationScheme)
        };
        foreach (var permission in permissions)
        {
            claims.Add(new Claim(ApiKeyAuthenticationDefaults.PermissionClaimType, permission));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(
            claims,
            ApiKeyAuthenticationDefaults.AuthenticationScheme));
    }
}