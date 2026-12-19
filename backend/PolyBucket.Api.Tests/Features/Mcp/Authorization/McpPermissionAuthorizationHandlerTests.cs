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
            new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ApiKeyAuthenticationDefaults.PermissionClaimType, PermissionConstants.API_WRITE_ACCESS)
                ],
                "ApiKey")),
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
            new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ApiKeyAuthenticationDefaults.PermissionClaimType, PermissionConstants.API_READ_ACCESS)
                ],
                "ApiKey")),
            null);

        _permissionService
            .Setup(s => s.HasPermissionAsync(userId, PermissionConstants.API_READ_ACCESS))
            .ReturnsAsync(true);

        // Act
        await handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.ShouldBeTrue();
    }
}