using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Features.SystemSettings.UpdateTokenSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateTokenSettings.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateTokenSettings;

public class UpdateTokenSettingsControllerTests
{
    [Fact(DisplayName = "When update succeeds, UpdateTokenSettings returns Ok.")]
    public async Task UpdateTokenSettings_Success_ReturnsOk()
    {
        // Arrange
        var settings = new TokenSettings { AccessTokenExpiryHours = 1 };
        var service = new Mock<IUpdateTokenSettingsService>();
        service.Setup(s => s.UpdateTokenSettingsAsync(settings, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var controller = new UpdateTokenSettingsController(service.Object);

        // Act
        var result = await controller.UpdateTokenSettings(settings, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When the service returns false, update token settings returns BadRequest.")]
    public async Task UpdateTokenSettings_ServiceFailure_ReturnsBadRequest()
    {
        // Arrange
        var settings = new TokenSettings { AccessTokenExpiryHours = 2, RefreshTokenExpiryDays = 3 };
        var service = new Mock<IUpdateTokenSettingsService>();
        service.Setup(s => s.UpdateTokenSettingsAsync(settings, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var controller = new UpdateTokenSettingsController(service.Object);

        // Act
        var result = await controller.UpdateTokenSettings(settings, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the service rejects the range, update token settings returns BadRequest.")]
    public async Task UpdateTokenSettings_ArgumentException_ReturnsBadRequest()
    {
        // Arrange
        var settings = new TokenSettings { AccessTokenExpiryHours = 0, RefreshTokenExpiryDays = 7 };
        var service = new Mock<IUpdateTokenSettingsService>();
        service
            .Setup(s => s.UpdateTokenSettingsAsync(settings, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("Access token expiry hours must be between 1 and 24"));
        var controller = new UpdateTokenSettingsController(service.Object);

        // Act
        var result = await controller.UpdateTokenSettings(settings, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }
}
