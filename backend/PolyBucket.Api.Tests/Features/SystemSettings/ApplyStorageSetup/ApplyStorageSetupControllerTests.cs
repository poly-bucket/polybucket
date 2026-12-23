using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.ApplyStorageSetup.Domain;
using PolyBucket.Api.Features.SystemSettings.ApplyStorageSetup.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.ApplyStorageSetup;

public class ApplyStorageSetupControllerTests
{
    [Fact(DisplayName = "The apply storage setup controller requires ADMIN_SYSTEM_SETTINGS.")]
    public void Controller_ShouldRequireSystemSettingsPermission()
    {
        // Arrange
        var permissionsField = typeof(RequirePermissionAttribute).GetField("_permissions", BindingFlags.NonPublic | BindingFlags.Instance);

        // Act
        var authorizeAttr = typeof(ApplyStorageSetupController).GetCustomAttribute<AuthorizeAttribute>();
        var permissionAttr = typeof(ApplyStorageSetupController).GetCustomAttribute<RequirePermissionAttribute>();

        // Assert
        authorizeAttr.ShouldNotBeNull();
        permissionAttr.ShouldNotBeNull();
        var permissions = (string[])permissionsField!.GetValue(permissionAttr!)!;
        permissions.ShouldContain(PermissionConstants.ADMIN_SYSTEM_SETTINGS);
    }

    [Fact(DisplayName = "When storage apply succeeds, ApplyStorageSetup returns Accepted.")]
    public async Task ApplyStorageSetup_Success_ReturnsAccepted()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = new Mock<IApplyStorageSetupService>();
        service.Setup(s => s.ApplyStorageSetupAsync(It.IsAny<ApplyStorageSetupCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApplyStorageSetupResponse { Success = true, RestartScheduled = true });
        var controller = new ApplyStorageSetupController(service.Object).WithUser(userId);

        // Act
        var result = await controller.ApplyStorageSetup(CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<AcceptedResult>();
        service.Verify(
            s => s.ApplyStorageSetupAsync(
                It.Is<ApplyStorageSetupCommand>(c => c.TriggeredByUserId == userId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}