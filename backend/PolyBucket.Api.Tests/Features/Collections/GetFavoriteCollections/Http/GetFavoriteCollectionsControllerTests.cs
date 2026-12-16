using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Collections.GetFavoriteCollections.Http;
using PolyBucket.Api.Features.Collections.GetFavoriteCollections.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Collections.GetFavoriteCollections.Http;

public class GetFavoriteCollectionsControllerTests
{
    [Fact(DisplayName = "When the user id claim is not a guid, GetFavoriteCollections returns Unauthorized.")]
    public async Task GetFavoriteCollections_NonGuidUser_ReturnsUnauthorized()
    {
        // Arrange
        var repository = new Mock<IGetFavoriteCollectionsRepository>();
        var controller = Controller(repository.Object, "not-a-guid");

        // Act
        var result = await controller.GetFavoriteCollections();

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
        repository.Verify(r => r.GetFavoriteCollectionsByUserIdAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the repository throws, GetFavoriteCollections returns 500.")]
    public async Task GetFavoriteCollections_RepositoryThrows_Returns500()
    {
        // Arrange
        var repository = new Mock<IGetFavoriteCollectionsRepository>();
        repository
            .Setup(r => r.GetFavoriteCollectionsByUserIdAsync(It.IsAny<Guid>()))
            .ThrowsAsync(new InvalidOperationException("db"));
        var controller = Controller(repository.Object, Guid.NewGuid().ToString());

        // Act
        var result = await controller.GetFavoriteCollections();

        // Assert
        result.ShouldBeOfType<ObjectResult>().StatusCode.ShouldBe(500);
    }

    private static GetFavoriteCollectionsController Controller(IGetFavoriteCollectionsRepository repository, string userId)
    {
        var controller = new GetFavoriteCollectionsController(repository);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, userId)],
                    "Test"))
            }
        };
        return controller;
    }
}
