using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Categories.DeleteAllCategories.Domain;
using PolyBucket.Api.Features.Categories.DeleteAllCategories.Http;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Categories.DeleteAllCategories;

public class DeleteAllCategoriesControllerTests
{
    [Fact(DisplayName = "When deleting all categories and the service succeeds, the controller returns Ok with the deleted count.")]
    public async Task DeleteAllCategories_WhenServiceSucceeds_ReturnsOk()
    {
        var mock = new Mock<IDeleteAllCategoriesService>();
        mock
            .Setup(s => s.DeleteAllCategoriesAsync(
                It.IsAny<DeleteAllCategoriesRequest>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeleteAllCategoriesResponse
            {
                Success = true,
                Message = "ok",
                DeletedCount = 2,
                DeletedAt = DateTime.UtcNow
            });

        var log = new Mock<ILogger<DeleteAllCategoriesController>>();
        var controller = new DeleteAllCategoriesController(mock.Object, log.Object);
        var userId = Guid.NewGuid();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) },
                    "Test"))
            }
        };

        var result = await controller.DeleteAllCategories(
            new DeleteAllCategoriesRequest { AdminPassword = "s" },
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var body = Assert.IsType<DeleteAllCategoriesResponse>(ok.Value);
        Assert.Equal(2, body.DeletedCount);
    }

    [Fact(DisplayName = "When the service throws UnauthorizedAccessException, the controller returns Unauthorized.")]
    public async Task DeleteAllCategories_WhenUnauthorized_ReturnsUnauthorized()
    {
        var mock = new Mock<IDeleteAllCategoriesService>();
        mock
            .Setup(s => s.DeleteAllCategoriesAsync(
                It.IsAny<DeleteAllCategoriesRequest>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("bad password"));

        var log = new Mock<ILogger<DeleteAllCategoriesController>>();
        var controller = new DeleteAllCategoriesController(mock.Object, log.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
                    "Test"))
            }
        };

        var result = await controller.DeleteAllCategories(
            new DeleteAllCategoriesRequest { AdminPassword = "wrong" },
            CancellationToken.None);

        Assert.IsType<UnauthorizedObjectResult>(result.Result);
    }

    [Fact(DisplayName = "When the model state is invalid, DeleteAllCategories returns BadRequest.")]
    public async Task DeleteAllCategories_InvalidModel_ReturnsBadRequest()
    {
        // Arrange
        var mock = new Mock<IDeleteAllCategoriesService>();
        var controller = new DeleteAllCategoriesController(mock.Object, new Mock<ILogger<DeleteAllCategoriesController>>().Object);
        controller.ModelState.AddModelError("AdminPassword", "The AdminPassword field is required.");

        // Act
        var result = await controller.DeleteAllCategories(new DeleteAllCategoriesRequest(), CancellationToken.None);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result.Result);
        mock.Verify(s => s.DeleteAllCategoriesAsync(
            It.IsAny<DeleteAllCategoriesRequest>(),
            It.IsAny<ClaimsPrincipal>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the service throws an unexpected error, DeleteAllCategories returns 500.")]
    public async Task DeleteAllCategories_UnexpectedError_Returns500()
    {
        // Arrange
        var mock = new Mock<IDeleteAllCategoriesService>();
        mock
            .Setup(s => s.DeleteAllCategoriesAsync(
                It.IsAny<DeleteAllCategoriesRequest>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));
        var controller = new DeleteAllCategoriesController(mock.Object, new Mock<ILogger<DeleteAllCategoriesController>>().Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
                    "Test"))
            }
        };

        // Act
        var result = await controller.DeleteAllCategories(
            new DeleteAllCategoriesRequest { AdminPassword = "secret" },
            CancellationToken.None);

        // Assert
        var status = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, status.StatusCode);
        Assert.Equal("An unexpected error occurred while deleting all categories", status.Value);
    }
}
