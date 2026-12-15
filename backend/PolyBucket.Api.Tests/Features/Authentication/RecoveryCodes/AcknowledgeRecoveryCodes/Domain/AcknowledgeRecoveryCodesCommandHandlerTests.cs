using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Authentication.RecoveryCodes.AcknowledgeRecoveryCodes.Domain;
using PolyBucket.Api.Features.Authentication.RecoveryCodes.AcknowledgeRecoveryCodes.Repository;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Users;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.RecoveryCodes.AcknowledgeRecoveryCodes.Domain;

public class AcknowledgeRecoveryCodesCommandHandlerTests
{
    [Fact(DisplayName = "When the caller has no user id, acknowledge recovery codes throws Unauthorized.")]
    public async Task Handle_NoUser_Throws()
    {
        // Arrange
        var handler = Create(null, new Mock<IAcknowledgeRecoveryCodesRepository>());

        // Act
        var act = () => handler.Handle(CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When the user is missing, acknowledge recovery codes throws Unauthorized.")]
    public async Task Handle_UnknownUser_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var repository = new Mock<IAcknowledgeRecoveryCodesRepository>();
        repository.Setup(item => item.GetUserAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        // Act
        var act = () => Create(Context(userId), repository).Handle(CancellationToken.None);

        // Assert
        await Should.ThrowAsync<UnauthorizedAccessException>(act);
    }

    [Fact(DisplayName = "When acknowledge succeeds, the pending payload is cleared and an audit row is added.")]
    public async Task Handle_Success_ClearsPayload()
    {
        // Arrange
        var user = new User
        {
            Id = Guid.NewGuid(),
            ProtectedPendingRecoveryCodesPayload = "payload"
        };
        var repository = new Mock<IAcknowledgeRecoveryCodesRepository>();
        repository.Setup(item => item.GetUserAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var handler = Create(Context(user.Id), repository);

        // Act
        await handler.Handle(CancellationToken.None);
        await handler.Handle(CancellationToken.None);

        // Assert
        user.RecoveryCodesAcknowledgedAt.ShouldNotBeNull();
        user.ProtectedPendingRecoveryCodesPayload.ShouldBeNull();
        repository.Verify(item => item.AddAuditLog(It.Is<UserAuditLog>(log => log.Action == UserAuditAction.RecoveryCodesAcknowledged)), Times.Exactly(2));
        repository.Verify(item => item.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private static AcknowledgeRecoveryCodesCommandHandler Create(HttpContext? httpContext, Mock<IAcknowledgeRecoveryCodesRepository> repository)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(item => item.HttpContext).Returns(httpContext);
        return new AcknowledgeRecoveryCodesCommandHandler(accessor.Object, repository.Object, TimeProvider.System);
    }

    private static DefaultHttpContext Context(Guid userId)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "Test"));
        return httpContext;
    }
}
