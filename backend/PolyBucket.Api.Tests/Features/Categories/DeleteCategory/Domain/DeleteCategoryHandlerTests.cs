using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Categories.DeleteCategory.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.DeleteCategory.Domain;

public class DeleteCategoryHandlerTests
{
    [Fact(DisplayName = "When the user context is missing, DeleteCategory throws Unauthorized.")]
    public async Task Handle_NullUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = new Mock<IDeleteCategoryService>();
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var handler = new DeleteCategoryHandler(service.Object, accessor.Object);

        // Act
        var act = () => handler.Handle(new DeleteCategoryCommand { Id = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User context not available");
        service.Verify(
            s => s.DeleteCategoryAsync(It.IsAny<DeleteCategoryCommand>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>()),
            Times.Never);
    }
}
