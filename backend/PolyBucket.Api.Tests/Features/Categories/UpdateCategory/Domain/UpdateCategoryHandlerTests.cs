using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Categories.UpdateCategory.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.UpdateCategory.Domain;

public class UpdateCategoryHandlerTests
{
    [Fact(DisplayName = "When the user context is missing, UpdateCategory throws Unauthorized.")]
    public async Task Handle_NullUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = new Mock<IUpdateCategoryService>();
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var handler = new UpdateCategoryHandler(service.Object, accessor.Object);

        // Act
        var act = () => handler.Handle(new UpdateCategoryCommand { Name = "Tools" }, CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User context not available");
        service.Verify(
            s => s.UpdateCategoryAsync(It.IsAny<UpdateCategoryCommand>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>()),
            Times.Never);
    }
}
