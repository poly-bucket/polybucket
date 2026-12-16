using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Domain;
using PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.SetFileTypeUploadLimits;

public class SetFileTypeUploadLimitsControllerTests
{
    [Fact(DisplayName = "When apply-to-all clears the type file limit, the endpoint returns Ok.")]
    public async Task SetLimits_ApplyToAllWithNullLimit_ReturnsOk()
    {
        // Arrange
        var response = new SetFileTypeUploadLimitsResponse { Success = true, UpdatedCount = 4 };
        var service = new Mock<ISetFileTypeUploadLimitsService>();
        service
            .Setup(s => s.SetLimitsAsync(It.IsAny<SetFileTypeUploadLimitsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = new SetFileTypeUploadLimitsController(service.Object);
        var command = new SetFileTypeUploadLimitsCommand
        {
            ApplyToAll = true,
            MaxPerUpload = null
        };

        // Act
        var result = await controller.SetFileTypeUploadLimits(command, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When ids are provided, the endpoint returns Ok.")]
    public async Task SetLimits_WithIds_ReturnsOk()
    {
        // Arrange
        var response = new SetFileTypeUploadLimitsResponse { Success = true, UpdatedCount = 1 };
        var service = new Mock<ISetFileTypeUploadLimitsService>();
        service
            .Setup(s => s.SetLimitsAsync(It.IsAny<SetFileTypeUploadLimitsCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = new SetFileTypeUploadLimitsController(service.Object);
        var command = new SetFileTypeUploadLimitsCommand
        {
            Ids = new List<Guid> { Guid.NewGuid() },
            MaxPerUpload = 25
        };

        // Act
        var result = await controller.SetFileTypeUploadLimits(command, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When no ids are provided and apply-to-all is off, the endpoint returns BadRequest.")]
    public async Task SetLimits_EmptyIds_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<ISetFileTypeUploadLimitsService>();
        var controller = new SetFileTypeUploadLimitsController(service.Object);

        // Act
        var result = await controller.SetFileTypeUploadLimits(
            new SetFileTypeUploadLimitsCommand { Ids = new List<Guid>() },
            CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
        service.Verify(
            s => s.SetLimitsAsync(It.IsAny<SetFileTypeUploadLimitsCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the type file limit is zero, the endpoint returns BadRequest.")]
    public async Task SetLimits_ZeroLimit_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<ISetFileTypeUploadLimitsService>();
        var controller = new SetFileTypeUploadLimitsController(service.Object);

        // Act
        var result = await controller.SetFileTypeUploadLimits(
            new SetFileTypeUploadLimitsCommand
            {
                ApplyToAll = true,
                MaxPerUpload = 0
            },
            CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
        service.Verify(
            s => s.SetLimitsAsync(It.IsAny<SetFileTypeUploadLimitsCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the type file limit is above 1000, the endpoint returns BadRequest.")]
    public async Task SetLimits_LimitAboveMaximum_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<ISetFileTypeUploadLimitsService>();
        var controller = new SetFileTypeUploadLimitsController(service.Object);

        // Act
        var result = await controller.SetFileTypeUploadLimits(
            new SetFileTypeUploadLimitsCommand
            {
                ApplyToAll = true,
                MaxPerUpload = 1001
            },
            CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
        service.Verify(
            s => s.SetLimitsAsync(It.IsAny<SetFileTypeUploadLimitsCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When ids are null and apply-to-all is off, the endpoint returns BadRequest.")]
    public async Task SetLimits_NullIds_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<ISetFileTypeUploadLimitsService>();
        var controller = new SetFileTypeUploadLimitsController(service.Object);

        // Act
        var result = await controller.SetFileTypeUploadLimits(
            new SetFileTypeUploadLimitsCommand
            {
                ApplyToAll = false,
                Ids = null!
            },
            CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
        service.Verify(
            s => s.SetLimitsAsync(It.IsAny<SetFileTypeUploadLimitsCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
