using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Categories.GetCategories.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.GetCategories.Domain;

public class GetCategoriesHandlerTests
{
    [Fact(DisplayName = "When the user context is missing, GetCategories throws Unauthorized.")]
    public async Task Handle_NullUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = new Mock<IGetCategoriesService>();
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var handler = new GetCategoriesHandler(service.Object, accessor.Object);

        // Act
        var act = () => handler.Handle(new GetCategoriesQuery(), CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User context not available");
        service.Verify(
            s => s.GetCategoriesAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<GetCategoriesQuery>()),
            Times.Never);
    }
}
