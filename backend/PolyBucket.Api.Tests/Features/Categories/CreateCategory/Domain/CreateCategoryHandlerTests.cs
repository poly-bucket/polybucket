using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Categories.CreateCategory.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.CreateCategory.Domain;

public class CreateCategoryHandlerTests
{
    [Fact(DisplayName = "When the user context is missing, CreateCategory throws Unauthorized.")]
    public async Task Handle_NullUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = new Mock<ICreateCategoryService>();
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var handler = new CreateCategoryHandler(service.Object, accessor.Object);

        // Act
        var act = () => handler.Handle(new CreateCategoryCommand { Name = "Tools" }, CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User context not available");
        service.Verify(s => s.CreateCategoryAsync(It.IsAny<CreateCategoryCommand>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>()), Times.Never);
    }
}
