using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Models.DeleteModel.Domain;
using PolyBucket.Api.Features.Models.DeleteModel.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.DeleteModel;

public class DeleteModelControllerTests
{
    private readonly Mock<IDeleteModelService> _service = new();
    private readonly DeleteModelController _controller;

    public DeleteModelControllerTests()
    {
        _controller = new DeleteModelController(_service.Object, new Mock<ILogger<DeleteModelController>>().Object);
    }

    [Fact(DisplayName = "When the service deletes a model, the controller returns NoContent.")]
    public async Task DeleteModel_Success_ReturnsNoContent()
    {
        // Act
        var result = await _controller.DeleteModel(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NoContentResult>();
    }

    [Fact(DisplayName = "When the service throws ValidationException, the controller returns BadRequest.")]
    public async Task DeleteModel_ValidationException_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.DeleteModelAsync(It.IsAny<Guid>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException("bad"));

        // Act
        var result = await _controller.DeleteModel(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe("bad");
    }

    [Fact(DisplayName = "When the service throws ModelNotFoundException, the controller returns NotFound.")]
    public async Task DeleteModel_NotFound_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.DeleteModelAsync(It.IsAny<Guid>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ModelNotFoundException("missing"));

        // Act
        var result = await _controller.DeleteModel(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the service throws UnauthorizedAccessException, the controller returns Forbid.")]
    public async Task DeleteModel_Unauthorized_ReturnsForbid()
    {
        // Arrange
        _service.Setup(s => s.DeleteModelAsync(It.IsAny<Guid>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        // Act
        var result = await _controller.DeleteModel(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<ForbidResult>();
    }

    [Fact(DisplayName = "When the service throws an unexpected error, the controller returns 500.")]
    public async Task DeleteModel_Unexpected_Returns500()
    {
        // Arrange
        _service.Setup(s => s.DeleteModelAsync(It.IsAny<Guid>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));

        // Act
        var result = await _controller.DeleteModel(Guid.NewGuid(), CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        status.Value.ShouldBe("An error occurred while deleting the model");
    }
}
