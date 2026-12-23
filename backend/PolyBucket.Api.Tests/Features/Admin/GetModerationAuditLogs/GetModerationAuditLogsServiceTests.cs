using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Domain;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Http;
using PolyBucket.Api.Features.Admin.GetModerationAuditLogs.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Admin.GetModerationAuditLogs;

public class GetModerationAuditLogsServiceTests
{
    [Fact(DisplayName = "When MODERATION_VIEW_AUDIT_LOG is granted, GetAuditLogs returns the repository body.")]
    public async Task GetAuditLogsAsync_WithPermission_ReturnsRepositoryBody()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var query = new GetModerationAuditLogsQuery { Page = 2, PageSize = 5, Action = "Approve" };
        var expected = new ModerationAuditResponseDto { TotalCount = 4 };
        var repository = new Mock<IGetModerationAuditLogsRepository>();
        repository.Setup(item => item.GetAuditLogsAsync(query, It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var permissionService = new Mock<IPermissionService>();
        permissionService
            .Setup(p => p.HasPermissionAsync(userId, PermissionConstants.MODERATION_VIEW_AUDIT_LOG))
            .ReturnsAsync(true);
        var service = new GetModerationAuditLogsService(repository.Object, permissionService.Object);

        // Act
        var result = await service.GetAuditLogsAsync(userId, query);

        // Assert
        result.ShouldBe(expected);
        repository.Verify(item => item.GetAuditLogsAsync(query, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When MODERATION_VIEW_AUDIT_LOG is denied, GetAuditLogs returns null.")]
    public async Task GetAuditLogsAsync_WithoutPermission_ReturnsNull()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new Mock<IGetModerationAuditLogsRepository>();
        var permissionService = new Mock<IPermissionService>();
        permissionService
            .Setup(p => p.HasPermissionAsync(userId, PermissionConstants.MODERATION_VIEW_AUDIT_LOG))
            .ReturnsAsync(false);
        var service = new GetModerationAuditLogsService(repository.Object, permissionService.Object);

        // Act
        var result = await service.GetAuditLogsAsync(userId, new GetModerationAuditLogsQuery());

        // Assert
        result.ShouldBeNull();
        repository.Verify(
            item => item.GetAuditLogsAsync(It.IsAny<GetModerationAuditLogsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}