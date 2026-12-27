using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Models.DeleteAllModels.Domain;
using PolyBucket.Api.Features.Models.DeleteAllModels.Repository;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.DeleteAllModels;

public class DeleteAllModelsServiceTests
{
    private const string StoredHash = "stored-admin-hash";
    private const string ValidPassword = "ValidAdminPassword123!";
    private readonly Mock<IDeleteAllModelsRepository> _models = new();
    private readonly Mock<IDeleteAllModelsUserRepository> _users = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly DeleteAllModelsService _service;

    public DeleteAllModelsServiceTests()
    {
        _passwordHasher.Setup(h => h.VerifyPassword(ValidPassword, StoredHash)).Returns(true);
        _service = new DeleteAllModelsService(
            _models.Object,
            _users.Object,
            _permissions.Object,
            _passwordHasher.Object,
            new Mock<ILogger<DeleteAllModelsService>>().Object);
    }

    [Fact(DisplayName = "When the caller has no user id, delete all models throws UnauthorizedAccessException.")]
    public async Task DeleteAll_MissingUserId_ThrowsUnauthorized()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _service.DeleteAllModelsAsync(Request("secret"), user, CancellationToken.None));

        // Assert
        error.Message.ShouldContain("not authenticated");
        _users.Verify(u => u.GetByIdAsNoTrackingAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller is not in the database, delete all models throws UnauthorizedAccessException.")]
    public async Task DeleteAll_UnknownUser_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _users.Setup(u => u.GetByIdAsNoTrackingAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        // Act
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _service.DeleteAllModelsAsync(Request("secret"), User(userId), CancellationToken.None));

        // Assert
        error.Message.ShouldContain("not found");
    }

    [Fact(DisplayName = "When the admin password is blank, delete all models throws UnauthorizedAccessException.")]
    public async Task DeleteAll_BlankPassword_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _users.Setup(u => u.GetByIdAsNoTrackingAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = userId, Email = "admin@example.com" });

        // Act
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _service.DeleteAllModelsAsync(Request(""), User(userId), CancellationToken.None));

        // Assert
        error.Message.ShouldContain("password");
        _permissions.Verify(p => p.IsAdminAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact(DisplayName = "When the caller is not an admin, delete all models throws UnauthorizedAccessException.")]
    public async Task DeleteAll_NonAdmin_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        GivenUser(userId);
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(false);

        // Act
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _service.DeleteAllModelsAsync(Request("any-non-blank"), User(userId), CancellationToken.None));

        // Assert
        error.Message.ShouldContain("administrators");
        _models.Verify(m => m.DeleteAllModelsAndReturnCountAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the admin password is incorrect, delete all models throws UnauthorizedAccessException.")]
    public async Task DeleteAll_WrongPassword_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        GivenUser(userId);
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(true);

        // Act
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _service.DeleteAllModelsAsync(Request("wrong-password"), User(userId), CancellationToken.None));

        // Assert
        error.Message.ShouldContain("Invalid admin password");
        _models.Verify(m => m.DeleteAllModelsAndReturnCountAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the admin account has no password hash, delete all models throws UnauthorizedAccessException.")]
    public async Task DeleteAll_MissingPasswordHash_ThrowsUnauthorized()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _users.Setup(u => u.GetByIdAsNoTrackingAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = userId, Email = "admin@example.com", PasswordHash = string.Empty });
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(true);

        // Act
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            _service.DeleteAllModelsAsync(Request(ValidPassword), User(userId), CancellationToken.None));

        // Assert
        error.Message.ShouldContain("Invalid admin password");
        _models.Verify(m => m.DeleteAllModelsAndReturnCountAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When an admin sends a valid password and no models exist, the deleted count is zero.")]
    public async Task DeleteAll_AdminWithNoModels_ReturnsZero()
    {
        // Arrange
        var userId = Guid.NewGuid();
        GivenUser(userId);
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(true);
        _models.Setup(m => m.DeleteAllModelsAndReturnCountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0);

        // Act
        var result = await _service.DeleteAllModelsAsync(Request(ValidPassword), User(userId), CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.DeletedCount.ShouldBe(0);
        result.Message.ShouldBe("No models found to delete");
    }

    [Fact(DisplayName = "When an admin deletes models with a valid password, the service returns the deleted count.")]
    public async Task DeleteAll_AdminWithModels_ReturnsCount()
    {
        // Arrange
        var userId = Guid.NewGuid();
        GivenUser(userId);
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(true);
        _models.Setup(m => m.DeleteAllModelsAndReturnCountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(4);

        // Act
        var result = await _service.DeleteAllModelsAsync(Request(ValidPassword), User(userId), CancellationToken.None);

        // Assert
        result.Success.ShouldBeTrue();
        result.DeletedCount.ShouldBe(4);
        result.Message.ShouldContain("4");
    }

    [Fact(DisplayName = "When the repository fails, delete all models throws InvalidOperationException.")]
    public async Task DeleteAll_RepositoryFailure_ThrowsInvalidOperation()
    {
        // Arrange
        var userId = Guid.NewGuid();
        GivenUser(userId);
        _permissions.Setup(p => p.IsAdminAsync(userId)).ReturnsAsync(true);
        _models.Setup(m => m.DeleteAllModelsAndReturnCountAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("db"));

        // Act
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            _service.DeleteAllModelsAsync(Request(ValidPassword), User(userId), CancellationToken.None));

        // Assert
        error.InnerException.ShouldNotBeNull();
        error.InnerException!.Message.ShouldBe("db");
    }

    private void GivenUser(Guid userId)
    {
        _users.Setup(u => u.GetByIdAsNoTrackingAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = userId, Email = "admin@example.com", PasswordHash = StoredHash });
    }

    private static DeleteAllModelsRequest Request(string password) => new() { AdminPassword = password };

    private static ClaimsPrincipal User(Guid userId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "test"));
}
