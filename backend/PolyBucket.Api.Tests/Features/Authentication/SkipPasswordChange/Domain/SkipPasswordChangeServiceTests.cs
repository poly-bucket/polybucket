using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Authentication.SkipPasswordChange.Domain;
using PolyBucket.Api.Features.Authentication.SkipPasswordChange.Repository;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.SkipPasswordChange.Domain;

public class SkipPasswordChangeServiceTests
{
    private readonly Mock<ISkipPasswordChangeRepository> _repository = new();
    private readonly Mock<IRecoveryCodePresentationService> _recoveryCodes = new();

    private SkipPasswordChangeService CreateService(HttpContext? httpContext)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(item => item.HttpContext).Returns(httpContext);
        return new SkipPasswordChangeService(
            _repository.Object,
            accessor.Object,
            _recoveryCodes.Object,
            NullLogger<SkipPasswordChangeService>.Instance);
    }

    [Fact(DisplayName = "When the caller has no user id, skip password change returns failure.")]
    public async Task Skip_NoUser_ReturnsUnauthenticated()
    {
        // Act
        var response = await CreateService(null).SkipPasswordChangeAsync(CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("User not authenticated");
    }

    [Fact(DisplayName = "When the user does not exist, skip password change returns failure.")]
    public async Task Skip_UnknownUser_ReturnsNotFoundMessage()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(item => item.GetUserForSkipAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        // Act
        var response = await CreateService(ContextFor(userId)).SkipPasswordChangeAsync(CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("User not found");
    }

    [Fact(DisplayName = "When the caller is not an administrator, skip password change returns failure.")]
    public async Task Skip_NonAdmin_ReturnsFailure()
    {
        // Arrange
        var user = AdminUser(Guid.NewGuid(), completed: false);
        user.Role = new Role { Name = "User" };
        _repository.Setup(item => item.GetUserForSkipAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        // Act
        var response = await CreateService(ContextFor(user.Id)).SkipPasswordChangeAsync(CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("Password change can only be skipped by admin users during first-time setup");
        _repository.Verify(item => item.MarkAdminConfiguredAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the administrator already completed first-time setup, skip password change returns failure.")]
    public async Task Skip_SetupComplete_ReturnsFailure()
    {
        // Arrange
        var user = AdminUser(Guid.NewGuid(), completed: true);
        _repository.Setup(item => item.GetUserForSkipAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        // Act
        var response = await CreateService(ContextFor(user.Id)).SkipPasswordChangeAsync(CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("Password change can only be skipped by admin users during first-time setup");
    }

    [Fact(DisplayName = "When an administrator is in first-time setup, skip password change marks the administrator configured.")]
    public async Task Skip_AdminDuringSetup_ReturnsCodes()
    {
        // Arrange
        var user = AdminUser(Guid.NewGuid(), completed: false);
        _repository.Setup(item => item.GetUserForSkipAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _recoveryCodes.Setup(item => item.TryGetPendingRecoveryCodes(user)).Returns(new List<string> { "CODE-1" });

        // Act
        var response = await CreateService(ContextFor(user.Id)).SkipPasswordChangeAsync(CancellationToken.None);

        // Assert
        response.Success.ShouldBeTrue();
        response.RequiresFirstTimeSetup.ShouldBeTrue();
        response.RecoveryCodes.ShouldBe(new[] { "CODE-1" });
        _repository.Verify(item => item.MarkAdminConfiguredAsync(user.Id, It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(item => item.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When saving the skip throws, skip password change returns the generic failure message.")]
    public async Task Skip_SaveThrows_ReturnsGenericFailure()
    {
        // Arrange
        var user = AdminUser(Guid.NewGuid(), completed: false);
        _repository.Setup(item => item.GetUserForSkipAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _repository.Setup(item => item.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("db"));

        // Act
        var response = await CreateService(ContextFor(user.Id)).SkipPasswordChangeAsync(CancellationToken.None);

        // Assert
        response.Success.ShouldBeFalse();
        response.Message.ShouldBe("Failed to skip password change. Please try again.");
    }

    private static HttpContext ContextFor(Guid userId)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())]));
        return httpContext;
    }

    private static User AdminUser(Guid userId, bool completed) => new()
    {
        Id = userId,
        HasCompletedFirstTimeSetup = completed,
        Role = new Role { Name = "Admin" }
    };
}
