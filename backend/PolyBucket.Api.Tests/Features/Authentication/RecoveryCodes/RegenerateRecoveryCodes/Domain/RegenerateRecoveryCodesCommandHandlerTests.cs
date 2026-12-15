using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Authentication.RecoveryCodes.RegenerateRecoveryCodes.Domain;
using PolyBucket.Api.Features.Authentication.RecoveryCodes.RegenerateRecoveryCodes.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Users;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.RecoveryCodes.RegenerateRecoveryCodes.Domain;

public class RegenerateRecoveryCodesCommandHandlerTests
{
    [Fact(DisplayName = "When the caller has no user id, regenerate recovery codes throws Unauthorized.")]
    public async Task Handle_NoUser_Throws()
    {
        // Act
        var act = () => Create(null, new Mock<IRegenerateRecoveryCodesRepository>(), new Mock<IRecoveryCodeProvisioningService>())
            .Handle(CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When the user is missing, regenerate recovery codes throws Unauthorized.")]
    public async Task Handle_UnknownUser_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new Mock<IRegenerateRecoveryCodesRepository>();
        repository.Setup(item => item.GetUserAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        // Act
        var act = () => Create(Context(userId), repository, new Mock<IRecoveryCodeProvisioningService>()).Handle(CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When regenerate succeeds, the pending display payload is not stored.")]
    public async Task Handle_Success_DoesNotStorePendingDisplay()
    {
        // Arrange
        var user = new User { Id = Guid.NewGuid() };
        var repository = new Mock<IRegenerateRecoveryCodesRepository>();
        repository.Setup(item => item.GetUserAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var provisioning = new Mock<IRecoveryCodeProvisioningService>();
        provisioning.Setup(item => item.ProvisionForNewUserAsync(
                user,
                user.Id,
                false,
                UserAuditAction.RecoveryCodesRegenerated,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "NEW-1" });

        // Act
        var response = await Create(Context(user.Id), repository, provisioning).Handle(CancellationToken.None);

        // Assert
        response.RecoveryCodes.ShouldBe(new[] { "NEW-1" });
        provisioning.Verify(item => item.ProvisionForNewUserAsync(
            user,
            user.Id,
            false,
            UserAuditAction.RecoveryCodesRegenerated,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static RegenerateRecoveryCodesCommandHandler Create(
        HttpContext? httpContext,
        Mock<IRegenerateRecoveryCodesRepository> repository,
        Mock<IRecoveryCodeProvisioningService> provisioning)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(item => item.HttpContext).Returns(httpContext);
        return new RegenerateRecoveryCodesCommandHandler(accessor.Object, repository.Object, provisioning.Object);
    }

    private static DefaultHttpContext Context(Guid userId)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
        return httpContext;
    }
}
