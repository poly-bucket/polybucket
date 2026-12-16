using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Categories.DeleteCategories.Domain;
using PolyBucket.Api.Features.Categories.DeleteCategory.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.DeleteCategories.Domain;

public class DeleteCategoriesHandlerTests
{
    [Fact(DisplayName = "When the user context is missing, DeleteCategories throws Unauthorized.")]
    public async Task Handle_NullUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = new Mock<IDeleteCategoryService>();
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var handler = new DeleteCategoriesHandler(service.Object, accessor.Object);

        // Act
        var act = () => handler.Handle(new DeleteCategoriesCommand { Ids = [Guid.NewGuid()] }, CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User context not available");
        service.Verify(
            s => s.DeleteCategoryAsync(It.IsAny<DeleteCategoryCommand>(), It.IsAny<ClaimsPrincipal>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the same id is repeated, DeleteCategories deletes it once.")]
    public async Task Handle_DuplicateIds_DeletesOnce()
    {
        // Arrange
        var id = Guid.NewGuid();
        var service = new Mock<IDeleteCategoryService>();
        service.Setup(s => s.DeleteCategoryAsync(It.IsAny<DeleteCategoryCommand>(), It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(new DeleteCategoryResponse { Name = "Tools", Success = true, Message = "deleted" });
        var handler = new DeleteCategoriesHandler(service.Object, Accessor());

        // Act
        var result = await handler.Handle(new DeleteCategoriesCommand { Ids = [id, id] }, CancellationToken.None);

        // Assert
        result.DeletedCount.ShouldBe(1);
        result.FailedCount.ShouldBe(0);
        service.Verify(s => s.DeleteCategoryAsync(
            It.Is<DeleteCategoryCommand>(command => command.Id == id),
            It.IsAny<ClaimsPrincipal>()), Times.Once);
    }

    [Fact(DisplayName = "When one delete fails, DeleteCategories keeps the successful row and reports both counts.")]
    public async Task Handle_InvalidOperation_CountsFailureAndContinues()
    {
        // Arrange
        var failedId = Guid.NewGuid();
        var deletedId = Guid.NewGuid();
        var service = new Mock<IDeleteCategoryService>();
        service.Setup(s => s.DeleteCategoryAsync(
                It.Is<DeleteCategoryCommand>(command => command.Id == failedId),
                It.IsAny<ClaimsPrincipal>()))
            .ThrowsAsync(new InvalidOperationException("Category is in use"));
        service.Setup(s => s.DeleteCategoryAsync(
                It.Is<DeleteCategoryCommand>(command => command.Id == deletedId),
                It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(new DeleteCategoryResponse { Name = "Tools", Success = true, Message = "deleted" });
        var handler = new DeleteCategoriesHandler(service.Object, Accessor());

        // Act
        var result = await handler.Handle(new DeleteCategoriesCommand { Ids = [failedId, deletedId] }, CancellationToken.None);

        // Assert
        result.DeletedCount.ShouldBe(1);
        result.FailedCount.ShouldBe(1);
        result.Results.Count.ShouldBe(2);
        result.Results.Single(item => item.Id == failedId).Success.ShouldBeFalse();
        result.Results.Single(item => item.Id == deletedId).Success.ShouldBeTrue();
        result.Results.Single(item => item.Id == deletedId).Name.ShouldBe("Tools");
    }

    private static IHttpContextAccessor Accessor()
    {
        var accessor = new Mock<IHttpContextAccessor>();
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
                "Test"))
        };
        accessor.Setup(a => a.HttpContext).Returns(context);
        return accessor.Object;
    }
}
