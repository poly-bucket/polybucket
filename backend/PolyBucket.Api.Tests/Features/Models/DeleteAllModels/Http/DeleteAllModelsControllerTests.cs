using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Models.DeleteAllModels.Domain;
using PolyBucket.Api.Features.Models.DeleteAllModels.Http;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.DeleteAllModels.Http;

public class DeleteAllModelsControllerTests
{
    [Fact(DisplayName = "When deleting all models and the service succeeds, the delete all models controller returns Ok with the deleted count.")]
    public async Task DeleteAllModels_WhenServiceSucceeds_ReturnsOk()
    {
        var mock = new Mock<IDeleteAllModelsService>();
        mock
            .Setup(s => s.DeleteAllModelsAsync(It.IsAny<DeleteAllModelsRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new DeleteAllModelsResponse
                {
                    Success = true,
                    Message = "ok",
                    DeletedCount = 1,
                    DeletedAt = DateTime.UtcNow
                });

        var log = new Mock<ILogger<DeleteAllModelsController>>();
        var controller = new DeleteAllModelsController(mock.Object, log.Object);
        var userId = Guid.NewGuid();
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) }
        };

        var result = await controller.DeleteAllModels(
            new DeleteAllModelsRequest { AdminPassword = "s" },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var body = Assert.IsType<DeleteAllModelsResponse>(ok.Value);
        Assert.Equal(1, body.DeletedCount);
    }

    [Fact(DisplayName = "When the service throws UnauthorizedAccessException, the delete all models controller returns Unauthorized.")]
    public async Task DeleteAllModels_WhenUnauthorized_ReturnsUnauthorized()
    {
        // Arrange
        var mock = new Mock<IDeleteAllModelsService>();
        mock
            .Setup(s => s.DeleteAllModelsAsync(It.IsAny<DeleteAllModelsRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("bad password"));
        var log = new Mock<ILogger<DeleteAllModelsController>>();
        var controller = new DeleteAllModelsController(mock.Object, log.Object);
        var userId = Guid.NewGuid();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"))
            }
        };

        // Act
        var result = await controller.DeleteAllModels(new DeleteAllModelsRequest { AdminPassword = "wrong" }, CancellationToken.None);

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact(DisplayName = "When the model state is invalid, the delete all models controller returns BadRequest and does not call the service.")]
    public async Task DeleteAllModels_InvalidModelState_ReturnsBadRequest()
    {
        // Arrange
        var mock = new Mock<IDeleteAllModelsService>();
        var controller = new DeleteAllModelsController(mock.Object, new Mock<ILogger<DeleteAllModelsController>>().Object);
        controller.ModelState.AddModelError("AdminPassword", "required");

        // Act
        var result = await controller.DeleteAllModels(new DeleteAllModelsRequest(), CancellationToken.None);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result.Result);
        mock.Verify(
            s => s.DeleteAllModelsAsync(It.IsAny<DeleteAllModelsRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the service throws InvalidOperationException, the delete all models controller returns 500.")]
    public async Task DeleteAllModels_InvalidOperation_Returns500()
    {
        // Arrange
        var mock = new Mock<IDeleteAllModelsService>();
        mock.Setup(s => s.DeleteAllModelsAsync(It.IsAny<DeleteAllModelsRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("failed"));
        var controller = new DeleteAllModelsController(mock.Object, new Mock<ILogger<DeleteAllModelsController>>().Object);

        // Act
        var result = await controller.DeleteAllModels(new DeleteAllModelsRequest { AdminPassword = "x" }, CancellationToken.None);

        // Assert
        var status = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, status.StatusCode);
    }

    [Fact(DisplayName = "When the service throws an unexpected exception, the delete all models controller returns 500.")]
    public async Task DeleteAllModels_UnexpectedException_Returns500()
    {
        // Arrange
        var mock = new Mock<IDeleteAllModelsService>();
        mock.Setup(s => s.DeleteAllModelsAsync(It.IsAny<DeleteAllModelsRequest>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("boom"));
        var controller = new DeleteAllModelsController(mock.Object, new Mock<ILogger<DeleteAllModelsController>>().Object);

        // Act
        var result = await controller.DeleteAllModels(new DeleteAllModelsRequest { AdminPassword = "x" }, CancellationToken.None);

        // Assert
        var status = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, status.StatusCode);
        Assert.Equal("An unexpected error occurred while deleting all models", status.Value);
    }
}
