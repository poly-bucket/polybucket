using System.Security.Claims;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Categories.CreateCategory.Domain;
using PolyBucket.Api.Features.Categories.CreateCategory.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.CreateCategory.Domain;

public class CreateCategoryServiceTests
{
    private readonly Mock<ICreateCategoryRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();

    private CreateCategoryService CreateService() => new(_repository.Object, _permissions.Object);

    [Fact(DisplayName = "When the user id is empty, CreateCategory throws Unauthorized and does not insert.")]
    public async Task CreateCategory_EmptyUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = CreateService();

        // Act
        var act = () => service.CreateCategoryAsync(new CreateCategoryCommand { Name = "Tools" }, Principal(Guid.Empty));

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User not authenticated");
        _repository.Verify(r => r.GetCategoryByNameAsync(It.IsAny<string>()), Times.Never);
        _repository.Verify(r => r.CreateCategoryAsync(It.IsAny<Category>()), Times.Never);
    }

    [Fact(DisplayName = "When the user lacks manage-categories, CreateCategory throws Unauthorized.")]
    public async Task CreateCategory_MissingPermission_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(false);
        var service = CreateService();

        // Act
        var act = () => service.CreateCategoryAsync(new CreateCategoryCommand { Name = "Tools" }, Principal(userId));

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User lacks permission to manage categories");
        _repository.Verify(r => r.CreateCategoryAsync(It.IsAny<Category>()), Times.Never);
    }

    [Fact(DisplayName = "When the name exists, CreateCategory throws and does not insert.")]
    public async Task CreateCategory_DuplicateName_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoryByNameAsync("Tools")).ReturnsAsync(new Category { Id = Guid.NewGuid(), Name = "Tools" });
        var service = CreateService();

        // Act
        var act = () => service.CreateCategoryAsync(new CreateCategoryCommand { Name = "Tools" }, Principal(userId));

        // Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(act);
        error.Message.ShouldContain("already exists");
        _repository.Verify(r => r.CreateCategoryAsync(It.IsAny<Category>()), Times.Never);
    }

    [Fact(DisplayName = "When the name has surrounding spaces, CreateCategory stores the trimmed name and the caller id.")]
    public async Task CreateCategory_PaddedName_TrimsAndSetsCreator()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoryByNameAsync("  Tools  ")).ReturnsAsync((Category?)null);
        _repository.Setup(r => r.CreateCategoryAsync(It.IsAny<Category>())).ReturnsAsync((Category category) => category);
        var service = CreateService();

        // Act
        var result = await service.CreateCategoryAsync(new CreateCategoryCommand { Name = "  Tools  " }, Principal(userId));

        // Assert
        result.Name.ShouldBe("Tools");
        result.CreatedById.ShouldBe(userId);
        _repository.Verify(r => r.CreateCategoryAsync(It.Is<Category>(category =>
            category.Name == "Tools" && category.CreatedById == userId && category.UpdatedById == userId)), Times.Once);
    }

    private static ClaimsPrincipal Principal(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
}
