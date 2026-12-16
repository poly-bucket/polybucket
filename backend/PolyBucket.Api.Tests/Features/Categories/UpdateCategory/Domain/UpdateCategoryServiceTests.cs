using System.Security.Claims;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Categories.UpdateCategory.Domain;
using PolyBucket.Api.Features.Categories.UpdateCategory.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.UpdateCategory.Domain;

public class UpdateCategoryServiceTests
{
    private readonly Mock<IUpdateCategoryRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();

    private UpdateCategoryService CreateService() => new(_repository.Object, _permissions.Object);

    [Fact(DisplayName = "When the user id is empty, UpdateCategory throws Unauthorized.")]
    public async Task UpdateCategory_EmptyUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = CreateService();

        // Act
        var act = () => service.UpdateCategoryAsync(new UpdateCategoryCommand { Id = Guid.NewGuid(), Name = "Tools" }, Principal(Guid.Empty));

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User not authenticated");
        _repository.Verify(r => r.GetCategoryByIdAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the user lacks manage-categories, UpdateCategory throws Unauthorized.")]
    public async Task UpdateCategory_MissingPermission_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(false);
        var service = CreateService();

        // Act
        var act = () => service.UpdateCategoryAsync(new UpdateCategoryCommand { Id = Guid.NewGuid(), Name = "Tools" }, Principal(userId));

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User lacks permission to manage categories");
        _repository.Verify(r => r.UpdateCategoryAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the category is missing, UpdateCategory throws.")]
    public async Task UpdateCategory_Missing_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoryByIdAsync(id)).ReturnsAsync((Category?)null);
        var service = CreateService();

        // Act
        var act = () => service.UpdateCategoryAsync(new UpdateCategoryCommand { Id = id, Name = "Tools" }, Principal(userId));

        // Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(act);
        error.Message.ShouldContain("not found");
        _repository.Verify(r => r.UpdateCategoryAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When another category has the name, UpdateCategory throws.")]
    public async Task UpdateCategory_NameTaken_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoryByIdAsync(id)).ReturnsAsync(new Category { Id = id, Name = "Old" });
        _repository.Setup(r => r.GetCategoryByNameAsync("Tools")).ReturnsAsync(new Category { Id = Guid.NewGuid(), Name = "Tools" });
        var service = CreateService();

        // Act
        var act = () => service.UpdateCategoryAsync(new UpdateCategoryCommand { Id = id, Name = "Tools" }, Principal(userId));

        // Assert
        var error = await Should.ThrowAsync<InvalidOperationException>(act);
        error.Message.ShouldContain("already exists");
        _repository.Verify(r => r.UpdateCategoryAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the category keeps its name, UpdateCategory saves the row.")]
    public async Task UpdateCategory_SameName_Updates()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoryByIdAsync(id)).ReturnsAsync(new Category { Id = id, Name = "Tools" });
        _repository.Setup(r => r.GetCategoryByNameAsync("Tools")).ReturnsAsync(new Category { Id = id, Name = "Tools" });
        _repository.Setup(r => r.UpdateCategoryAsync(id, "Tools", "Detail", "#abc", userId)).ReturnsAsync(new Category
        {
            Id = id,
            Name = "Tools",
            Description = "Detail",
            Color = "#abc",
            UpdatedAt = DateTime.UtcNow,
            UpdatedById = userId
        });
        var service = CreateService();

        // Act
        var result = await service.UpdateCategoryAsync(
            new UpdateCategoryCommand { Id = id, Name = "Tools", Description = "Detail", Color = "#abc" },
            Principal(userId));

        // Assert
        result.Id.ShouldBe(id);
        result.Name.ShouldBe("Tools");
        result.UpdatedById.ShouldBe(userId);
    }

    [Fact(DisplayName = "When description and color are null, UpdateCategory stores empty strings.")]
    public async Task UpdateCategory_NullDescriptionAndColor_StoresEmpty()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var id = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetCategoryByIdAsync(id)).ReturnsAsync(new Category { Id = id, Name = "Tools" });
        _repository.Setup(r => r.GetCategoryByNameAsync("Tools")).ReturnsAsync((Category?)null);
        _repository.Setup(r => r.UpdateCategoryAsync(id, "Tools", string.Empty, string.Empty, userId)).ReturnsAsync(new Category
        {
            Id = id,
            Name = "Tools",
            Description = string.Empty,
            Color = string.Empty,
            UpdatedAt = DateTime.UtcNow,
            UpdatedById = userId
        });
        var service = CreateService();
        var command = new UpdateCategoryCommand { Id = id, Name = "Tools" };
        command.Description = null!;
        command.Color = null!;

        // Act
        var result = await service.UpdateCategoryAsync(command, Principal(userId));

        // Assert
        result.Description.ShouldBe(string.Empty);
        result.Color.ShouldBe(string.Empty);
        _repository.Verify(r => r.UpdateCategoryAsync(id, "Tools", string.Empty, string.Empty, userId), Times.Once);
    }

    private static ClaimsPrincipal Principal(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
}
