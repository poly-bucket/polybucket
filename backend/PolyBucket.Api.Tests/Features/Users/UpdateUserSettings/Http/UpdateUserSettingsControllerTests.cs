using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Users.UpdateUserSettings.Domain;
using PolyBucket.Api.Features.Users.UpdateUserSettings.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UpdateUserSettings.Http;

public class UpdateUserSettingsControllerTests
{
    private readonly Mock<IUpdateUserSettingsService> _service = new();
    private readonly Mock<ILogger<UpdateUserSettingsController>> _logger = new();

    [Fact(DisplayName = "When update succeeds, update user settings returns Ok.")]
    public async Task UpdateUserSettings_Valid_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _service.Setup(s => s.UpdateAsync(It.IsAny<UpdateUserSettingsCommand>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var controller = new UpdateUserSettingsController(_service.Object, _logger.Object).WithUser(userId);
        var request = new UpdateUserSettingsRequest { Language = "en", Theme = "dark" };

        // Act
        var result = await controller.UpdateUserSettings(request, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When the caller has no user id claim, update user settings returns Unauthorized.")]
    public async Task UpdateUserSettings_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new UpdateUserSettingsController(_service.Object, _logger.Object).WithUser(null);

        // Act
        var result = await controller.UpdateUserSettings(new UpdateUserSettingsRequest(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When hide collections on mobile is sent, the command carries the same value.")]
    public async Task UpdateUserSettings_HideCollectionsSidebarOnMobile_MapsToCommand()
    {
        // Arrange
        var userId = Guid.NewGuid();
        UpdateUserSettingsCommand? captured = null;
        _service
            .Setup(s => s.UpdateAsync(It.IsAny<UpdateUserSettingsCommand>(), It.IsAny<CancellationToken>()))
            .Callback<UpdateUserSettingsCommand, CancellationToken>((command, _) => captured = command)
            .Returns(Task.CompletedTask);
        var controller = new UpdateUserSettingsController(_service.Object, _logger.Object).WithUser(userId);
        var request = new UpdateUserSettingsRequest { HideCollectionsSidebarOnMobile = true };

        // Act
        var result = await controller.UpdateUserSettings(request, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
        captured.ShouldNotBeNull();
        captured!.HideCollectionsSidebarOnMobile.ShouldBe(true);
        captured.UserId.ShouldBe(userId);
    }
}
