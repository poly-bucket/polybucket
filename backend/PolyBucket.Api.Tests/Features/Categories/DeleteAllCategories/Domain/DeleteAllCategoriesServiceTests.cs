using System.Security.Claims;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Categories.DeleteAllCategories.Domain;
using PolyBucket.Api.Features.Categories.DeleteAllCategories.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.DeleteAllCategories.Domain;

public class DeleteAllCategoriesServiceTests
{
    private const string StoredHash = "stored-admin-hash";
    private const string ValidPassword = "ValidAdminPassword123!";
    private readonly Mock<IDeleteAllCategoriesRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();

    public DeleteAllCategoriesServiceTests()
    {
        _passwordHasher.Setup(h => h.VerifyPassword(ValidPassword, StoredHash)).Returns(true);
    }

    private DeleteAllCategoriesService CreateService() =>
        new(_repository.Object, _permissions.Object, _passwordHasher.Object, new Mock<ILogger<DeleteAllCategoriesService>>().Object);

    [Fact(DisplayName = "When the user id is empty, DeleteAllCategories throws Unauthorized.")]
    public async Task DeleteAll_EmptyUser_ThrowsUnauthorized()
    {
        // Arrange
        var service = CreateService();

        // Act
        var act = () => service.DeleteAllCategoriesAsync(
            new DeleteAllCategoriesRequest { AdminPassword = "secret" },
            Principal(Guid.Empty),
            CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User not authenticated");
        _repository.Verify(
            r => r.DeleteAllCategoriesAndReturnCountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the password is empty, DeleteAllCategories throws Unauthorized.")]
    public async Task DeleteAll_EmptyPassword_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var service = CreateService();

        // Act
        var act = () => service.DeleteAllCategoriesAsync(
            new DeleteAllCategoriesRequest { AdminPassword = "" },
            Principal(userId),
            CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("Admin password is required");
        _permissions.Verify(
            p => p.HasPermissionAsync(It.IsAny<Guid>(), It.IsAny<string>()),
            Times.Never);
        _repository.Verify(
            r => r.DeleteAllCategoriesAndReturnCountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the user lacks manage-categories, DeleteAllCategories throws Unauthorized.")]
    public async Task DeleteAll_MissingPermission_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(false);
        var service = CreateService();

        // Act
        var act = () => service.DeleteAllCategoriesAsync(
            new DeleteAllCategoriesRequest { AdminPassword = "secret" },
            Principal(userId),
            CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("User lacks permission to manage categories");
        _repository.Verify(
            r => r.DeleteAllCategoriesAndReturnCountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the password does not match the caller's hash, DeleteAllCategories throws Unauthorized.")]
    public async Task DeleteAll_WrongPassword_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetUserPasswordHashAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(StoredHash);
        var service = CreateService();

        // Act
        var act = () => service.DeleteAllCategoriesAsync(
            new DeleteAllCategoriesRequest { AdminPassword = "wrong-password" },
            Principal(userId),
            CancellationToken.None);

        // Assert
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(act);
        error.Message.ShouldBe("Invalid admin password");
        _repository.Verify(
            r => r.DeleteAllCategoriesAndReturnCountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When no categories exist and the password is valid, DeleteAllCategories returns success and a zero count.")]
    public async Task DeleteAll_ZeroRows_ReturnsSuccess()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetUserPasswordHashAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(StoredHash);
        _repository.Setup(r => r.DeleteAllCategoriesAndReturnCountAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        var service = CreateService();

        // Act
        var result = await service.DeleteAllCategoriesAsync(
            new DeleteAllCategoriesRequest { AdminPassword = ValidPassword },
            Principal(userId),
            CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.DeletedCount.ShouldBe(0);
        result.Message.ShouldBe("No categories found to delete");
    }

    [Fact(DisplayName = "When categories exist and the password is valid, DeleteAllCategories returns the deleted count.")]
    public async Task DeleteAll_PositiveCount_ReturnsCount()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _permissions.Setup(p => p.HasPermissionAsync(userId, PermissionConstants.ADMIN_MANAGE_CATEGORIES)).ReturnsAsync(true);
        _repository.Setup(r => r.GetUserPasswordHashAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(StoredHash);
        _repository.Setup(r => r.DeleteAllCategoriesAndReturnCountAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(3);
        var service = CreateService();

        // Act
        var result = await service.DeleteAllCategoriesAsync(
            new DeleteAllCategoriesRequest { AdminPassword = ValidPassword },
            Principal(userId),
            CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.DeletedCount.ShouldBe(3);
        result.Message.ShouldBe("Successfully deleted 3 categories");
    }

    private static ClaimsPrincipal Principal(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
}
