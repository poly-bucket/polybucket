using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Authentication.RecoveryCodes.GetPendingRecoveryCodesDisplay.Domain;
using PolyBucket.Api.Features.Authentication.RecoveryCodes.GetPendingRecoveryCodesDisplay.Http;
using PolyBucket.Api.Features.Authentication.RecoveryCodes.GetPendingRecoveryCodesDisplay.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Tests.Testing;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.RecoveryCodes.GetPendingRecoveryCodesDisplay.Domain;

public class GetPendingRecoveryCodesDisplayQueryHandlerTests
{
    private readonly Mock<IGetPendingRecoveryCodesDisplayRepository> _repository = new();
    private readonly Mock<IRecoveryCodePresentationService> _presentation = new();

    [Fact(DisplayName = "When the caller has no user id, pending recovery codes throw Unauthorized.")]
    public async Task Handle_NoUser_Throws()
    {
        // Act
        var act = () => CreateHandler(null).Handle(CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When the user is missing, pending recovery codes return null.")]
    public async Task Handle_UnknownUser_ReturnsNull()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(item => item.GetUserWithRoleAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        // Act
        var response = await CreateHandler(Context(userId)).Handle(CancellationToken.None);

        // Assert
        response.ShouldBeNull();
    }

    [Fact(DisplayName = "When the caller is not an administrator, pending recovery codes return null.")]
    public async Task Handle_NonAdmin_ReturnsNull()
    {
        // Arrange
        var user = UserFor(false);
        user.Role = new Role { Name = "User" };
        _repository.Setup(item => item.GetUserWithRoleAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        // Act
        var response = await CreateHandler(Context(user.Id)).Handle(CancellationToken.None);

        // Assert
        response.ShouldBeNull();
    }

    [Fact(DisplayName = "When the administrator finished setup, pending recovery codes return null.")]
    public async Task Handle_SetupComplete_ReturnsNull()
    {
        // Arrange
        var user = UserFor(completed: true);
        _repository.Setup(item => item.GetUserWithRoleAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        // Act
        var response = await CreateHandler(Context(user.Id)).Handle(CancellationToken.None);

        // Assert
        response.ShouldBeNull();
    }

    [Fact(DisplayName = "When the pending payload is empty, pending recovery codes return null.")]
    public async Task Handle_EmptyPayload_ReturnsNull()
    {
        // Arrange
        var user = UserFor(completed: false);
        _repository.Setup(item => item.GetUserWithRoleAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _presentation.Setup(item => item.TryGetPendingRecoveryCodes(user)).Returns((IReadOnlyList<string>?)null);

        // Act
        var response = await CreateHandler(Context(user.Id)).Handle(CancellationToken.None);

        // Assert
        response.ShouldBeNull();
    }

    [Fact(DisplayName = "When an administrator is in setup and codes are pending, the handler returns those codes.")]
    public async Task Handle_AdminDuringSetup_ReturnsCodes()
    {
        // Arrange
        var user = UserFor(completed: false);
        _repository.Setup(item => item.GetUserWithRoleAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _presentation.Setup(item => item.TryGetPendingRecoveryCodes(user)).Returns(new List<string> { "CODE-1" });

        // Act
        var response = await CreateHandler(Context(user.Id)).Handle(CancellationToken.None);

        // Assert
        response.ShouldNotBeNull();
        response!.RecoveryCodes.ShouldBe(new[] { "CODE-1" });
    }

    [Fact(DisplayName = "When the handler returns null, the pending display controller returns NotFound.")]
    public async Task Controller_Null_ReturnsNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _repository.Setup(item => item.GetUserWithRoleAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        var controller = new GetPendingRecoveryCodesDisplayController(CreateHandler(Context(userId))).WithUser(userId);

        // Act
        var result = await controller.GetPendingDisplay(CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }

    private GetPendingRecoveryCodesDisplayQueryHandler CreateHandler(HttpContext? httpContext)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(item => item.HttpContext).Returns(httpContext);
        return new GetPendingRecoveryCodesDisplayQueryHandler(accessor.Object, _repository.Object, _presentation.Object);
    }

    private static DefaultHttpContext Context(Guid userId)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
        return httpContext;
    }

    private static User UserFor(bool completed) => new()
    {
        Id = Guid.NewGuid(),
        HasCompletedFirstTimeSetup = completed,
        Role = new Role { Name = "Admin" }
    };
}
