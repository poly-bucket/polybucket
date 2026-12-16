using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Models.Common;
using PolyBucket.Api.Features.Models.UpdateModel.Domain;
using PolyBucket.Api.Features.Models.UpdateModel.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.UpdateModel;

public class UpdateModelControllerTests
{
    private readonly Mock<IUpdateModelService> _service = new();
    private readonly UpdateModelController _controller;

    public UpdateModelControllerTests()
    {
        _controller = new UpdateModelController(_service.Object, new Mock<ILogger<UpdateModelController>>().Object);
    }

    [Fact(DisplayName = "When the service updates a model, the controller returns Ok.")]
    public async Task UpdateModel_Success_ReturnsOk()
    {
        // Arrange
        var response = new UpdateModelResponse { Model = new ModelDto { Id = Guid.NewGuid(), Name = "Boat" } };
        _service.Setup(s => s.UpdateModelAsync(It.IsAny<Guid>(), It.IsAny<UpdateModelRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.UpdateModel(response.Model.Id, new UpdateModelRequest { Name = "Boat" }, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When the service throws ValidationException, the controller returns BadRequest.")]
    public async Task UpdateModel_ValidationException_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.UpdateModelAsync(It.IsAny<Guid>(), It.IsAny<UpdateModelRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException("bad"));

        // Act
        var result = await _controller.UpdateModel(Guid.NewGuid(), new UpdateModelRequest(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe("bad");
    }

    [Fact(DisplayName = "When the service throws ModelNotFoundException, the controller returns NotFound.")]
    public async Task UpdateModel_NotFound_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.UpdateModelAsync(It.IsAny<Guid>(), It.IsAny<UpdateModelRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ModelNotFoundException("missing"));

        // Act
        var result = await _controller.UpdateModel(Guid.NewGuid(), new UpdateModelRequest(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the service throws UnauthorizedAccessException, the controller returns Forbid.")]
    public async Task UpdateModel_Unauthorized_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.UpdateModelAsync(It.IsAny<Guid>(), It.IsAny<UpdateModelRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        // Act
        var result = await _controller.UpdateModel(Guid.NewGuid(), new UpdateModelRequest(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When the service throws an unexpected error, the controller returns 500.")]
    public async Task UpdateModel_Unexpected_Returns500()
    {
        // Arrange
        _service.Setup(s => s.UpdateModelAsync(It.IsAny<Guid>(), It.IsAny<UpdateModelRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));

        // Act
        var result = await _controller.UpdateModel(Guid.NewGuid(), new UpdateModelRequest(), CancellationToken.None);

        // Assert
        var status = result.Result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        status.Value.ShouldBe("An error occurred while updating the model");
    }
}
