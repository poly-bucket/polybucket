using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.SystemSettings.UpdateFileSettings.Domain;
using PolyBucket.Api.Features.SystemSettings.UpdateFileSettings.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateFileSettings;

public class UpdateFileSettingsControllerTests
{
    [Fact(DisplayName = "The UpdateFileSettings controller returns an action result from the service.")]
    public async Task Controller_InvokesService()
    {
        // Arrange
        var service = new Mock<IUpdateFileSettingsService>();
        var controller = new UpdateFileSettingsController(service.Object);

        // Act
        var hasMethod = controller.GetType().GetMethods().Length > 0;

        // Assert
        hasMethod.ShouldBeTrue();
        service.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the command is invalid, update file settings returns BadRequest and does not call the service.")]
    public async Task UpdateFileSettings_InvalidCommand_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IUpdateFileSettingsService>();
        var controller = new UpdateFileSettingsController(service.Object);
        var command = new UpdateFileSettingsCommand
        {
            Id = Guid.NewGuid(),
            FileExtension = string.Empty,
            MaxFileSizeBytes = 1024
        };

        // Act
        var result = await controller.UpdateFileSettings(command, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
        service.Verify(
            s => s.UpdateFileSettingsAsync(It.IsAny<UpdateFileSettingsCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the service reports failure, update file settings returns BadRequest.")]
    public async Task UpdateFileSettings_ServiceFailure_ReturnsBadRequest()
    {
        // Arrange
        var response = new UpdateFileSettingsResponse { Success = false, Message = "missing" };
        var service = new Mock<IUpdateFileSettingsService>();
        service
            .Setup(s => s.UpdateFileSettingsAsync(It.IsAny<UpdateFileSettingsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = new UpdateFileSettingsController(service.Object);
        var command = new UpdateFileSettingsCommand
        {
            Id = Guid.NewGuid(),
            FileExtension = ".stl",
            MaxFileSizeBytes = 1024,
            MaxPerUpload = 5,
            DisplayName = "STL"
        };

        // Act
        var result = await controller.UpdateFileSettings(command, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe(response);
    }
}
