using System;
using System.Reflection;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Domain;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Admin.GetModerationAuditLogs;

public class GetModerationAuditLogsControllerTests
{
    private readonly Mock<IGetModerationAuditLogsService> _service = new();
    private readonly Guid _adminUserId = Guid.NewGuid();

    private GetModerationAuditLogsController CreateController(Guid? userId) =>
        new GetModerationAuditLogsController(_service.Object).WithUser(userId);

    [Fact(DisplayName = "The moderation audit logs controller requires MODERATION_VIEW_AUDIT_LOG.")]
    public void Controller_ShouldRequireModerationAuditPermission()
    {
        // Arrange
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        var permissionAttr = typeof(GetModerationAuditLogsController).GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        permissionAttr.ShouldNotBeNull();
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.MODERATION_VIEW_AUDIT_LOG);
    }

    [Fact(DisplayName = "When the caller is an admin, GetAuditLogs returns Ok with paginated logs.")]
    public async Task GetAuditLogs_Admin_ReturnsOk()
    {
        // Arrange
        var body = new ModerationAuditResponseDto { TotalCount = 1, Logs = { new ModerationAuditLogItemDto { Id = Guid.NewGuid().ToString() } } };
        _service.Setup(s => s.GetAuditLogsAsync(_adminUserId, It.IsAny<GetModerationAuditLogsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(body);

        // Act
        var result = await CreateController(_adminUserId).GetAuditLogs();

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<ModerationAuditResponseDto>().TotalCount.ShouldBe(1);
    }

    [Fact(DisplayName = "When the caller has no user id, GetAuditLogs returns Unauthorized.")]
    public async Task GetAuditLogs_NoUser_ReturnsUnauthorized()
    {
        // Act
        var result = await CreateController(null).GetAuditLogs();

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedResult>();
    }

    [Fact(DisplayName = "When the caller identity only has a sub claim, GetAuditLogs returns Ok.")]
    public async Task GetAuditLogs_SubClaim_ReturnsOk()
    {
        // Arrange
        var body = new ModerationAuditResponseDto { TotalCount = 0 };
        _service.Setup(s => s.GetAuditLogsAsync(_adminUserId, It.IsAny<GetModerationAuditLogsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(body);
        var controller = new GetModerationAuditLogsController(_service.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim("sub", _adminUserId.ToString())],
                    "Test"))
            }
        };

        // Act
        var result = await controller.GetAuditLogs();

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<ModerationAuditResponseDto>().TotalCount.ShouldBe(0);
    }

    [Fact(DisplayName = "When the caller is not an admin, GetAuditLogs returns Forbid.")]
    public async Task GetAuditLogs_NonAdmin_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.GetAuditLogsAsync(It.IsAny<Guid>(), It.IsAny<GetModerationAuditLogsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModerationAuditResponseDto?)null);

        // Act
        var result = await CreateController(Guid.NewGuid()).GetAuditLogs();

        // Assert
        var forbid = result.Result.ShouldBeOfType<ForbidResult>();
        forbid.AuthenticationSchemes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When the caller user id is not a GUID, GetAuditLogs returns Unauthorized.")]
    public async Task GetAuditLogs_InvalidUserId_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new GetModerationAuditLogsController(_service.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
                    "Test"))
            }
        };

        // Act
        var result = await controller.GetAuditLogs();

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedResult>();
        _service.Verify(
            s => s.GetAuditLogsAsync(It.IsAny<Guid>(), It.IsAny<GetModerationAuditLogsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When query values are supplied, GetAuditLogs copies them to the service.")]
    public async Task GetAuditLogs_QueryValues_AreCopied()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var modelId = Guid.NewGuid().ToString();
        _service.Setup(s => s.GetAuditLogsAsync(
                _adminUserId,
                It.Is<GetModerationAuditLogsQuery>(query =>
                    query.Page == 3 &&
                    query.PageSize == 5 &&
                    query.Action == "Approve" &&
                    query.UserId == userId &&
                    query.ModelId == modelId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModerationAuditResponseDto { TotalCount = 7 });

        // Act
        var result = await CreateController(_adminUserId).GetAuditLogs(3, 5, "Approve", userId, modelId);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<ModerationAuditResponseDto>().TotalCount.ShouldBe(7);
    }

    [Fact(DisplayName = "When query values are omitted, GetAuditLogs sends page 1, page size 20, and null filters.")]
    public async Task GetAuditLogs_OmittedQuery_UsesDefaults()
    {
        // Arrange
        _service.Setup(s => s.GetAuditLogsAsync(
                _adminUserId,
                It.Is<GetModerationAuditLogsQuery>(query =>
                    query.Page == 1 &&
                    query.PageSize == 20 &&
                    query.Action == null &&
                    query.UserId == null &&
                    query.ModelId == null),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModerationAuditResponseDto());

        // Act
        var result = await CreateController(_adminUserId).GetAuditLogs();

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
    }
}
