using System.Security.Claims;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Categories.DeleteCategory.Domain;
using PolyBucket.Api.Features.Categories.DeleteCategory.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.DeleteCategory.Domain;

public class DeleteCategoryServiceTests
{
    private readonly Mock<IDeleteCategoryRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();

    private DeleteCategoryService CreateService() => new(_repository.Object, _permissions.Object);

    [Fact(DisplayName = "When the user id is empty, DeleteCategory throws Unauthorized.")]
    public async Task DeleteCategory_EmptyUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = CreateService();

        // Act
        var act = () => service.DeleteCategoryAsync(new DeleteCategoryCommand { Id = Guid.NewGuid() }, Principal(Guid.Empty));

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User not authenticated");
        _repository.Verify(r => r.GetCategoryByIdAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the user lacks manage-categories, DeleteCategory throws Unauthorized.")]
    public async Task DeleteCategory_MissingPermission_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(false);
        var service = CreateService();

        // Act
        var act = () => service.DeleteCategoryAsync(new DeleteCategoryCommand { Id = Guid.NewGuid() }, Principal(userId));

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User lacks permission to manage categories");
        _repository.Verify(r => r.DeleteCategoryAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the category is missing, DeleteCategory throws.")]
    public async Task DeleteCategory_Missing_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoryByIdAsync(id)).ReturnsAsync((Category?)null);
        var service = CreateService();

        // Act
        var act = () => service.DeleteCategoryAsync(new DeleteCategoryCommand { Id = id }, Principal(userId));

        // Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(act);
        error.Message.ShouldContain("not found");
        _repository.Verify(r => r.DeleteCategoryAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the category is in use, DeleteCategory throws.")]
    public async Task DeleteCategory_InUse_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoryByIdAsync(id)).ReturnsAsync(new Category { Id = id, Name = "Tools" });
        _repository.Setup(r => r.IsCategoryInUseAsync(id)).ReturnsAsync(true);
        var service = CreateService();

        // Act
        var act = () => service.DeleteCategoryAsync(new DeleteCategoryCommand { Id = id }, Principal(userId));

        // Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(act);
        error.Message.ShouldContain("in use");
        _repository.Verify(r => r.DeleteCategoryAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the category can be deleted, DeleteCategory records the caller.")]
    public async Task DeleteCategory_Success_UsesCallerId()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        var deletedAt = DateTime.UtcNow;
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoryByIdAsync(id)).ReturnsAsync(new Category { Id = id, Name = "Tools" });
        _repository.Setup(r => r.IsCategoryInUseAsync(id)).ReturnsAsync(false);
        _repository.Setup(r => r.DeleteCategoryAsync(id, userId)).ReturnsAsync(new Category
        {
            Id = id,
            Name = "Tools",
            DeletedAt = deletedAt,
            DeletedById = userId
        });
        var service = CreateService();

        // Act
        var result = await service.DeleteCategoryAsync(new DeleteCategoryCommand { Id = id }, Principal(userId));

        // Assert
        result.Success.ShouldBeTrue();
        result.Id.ShouldBe(id);
        result.Name.ShouldBe("Tools");
        result.DeletedById.ShouldBe(userId);
        result.DeletedAt.ShouldBe(deletedAt);
        _repository.Verify(r => r.DeleteCategoryAsync(id, userId), Times.Once);
    }

    private static ClaimsPrincipal Principal(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
}
