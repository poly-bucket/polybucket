using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using Moq;
using PolyBucket.Api.Features.Authentication.RecoveryCodeResetPassword.Domain;
using PolyBucket.Api.Features.Authentication.RecoveryCodeResetPassword.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Database.Entities.Authentication;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Email;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.RecoveryCodeResetPassword;

public class RecoveryCodeResetPasswordCommandHandlerTests
{
    [Fact(DisplayName = "When the recovery code is invalid, the handler throws with a generic message.")]
    public async Task Handle_InvalidCode_Throws()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User { Id = userId, Email = "user@test.com", Username = "user" };
        var repository = new Mock<IRecoveryCodeResetPasswordRepository>();
        repository.Setup(r => r.FindUserByEmailOrUsernameAsync("user@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var recoveryRepository = new Mock<IRecoveryCodeRepository>();
        recoveryRepository.Setup(r => r.GetUnusedCodesForUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AccountRecoveryCode>());

        var recoveryService = new RecoveryCodeService(
            Microsoft.Extensions.Options.Options.Create(new PolyBucket.Api.Features.Authentication.Domain.RecoveryCodeSettings()),
            new RecoveryCodeProtector(new EphemeralDataProtectionProvider()));

        var handler = new RecoveryCodeResetPasswordCommandHandler(
            repository.Object,
            recoveryRepository.Object,
            recoveryService,
            Mock.Of<IPasswordHasher>(),
            Mock.Of<IAccountEmailService>(),
            TimeProvider.System,
            Mock.Of<ILogger<RecoveryCodeResetPasswordCommandHandler>>());

        // Act
        var act = () => handler.Handle(new RecoveryCodeResetPasswordCommand
        {
            EmailOrUsername = "user@test.com",
            RecoveryCode = "NOT-A-VALID-CODE",
            NewPassword = "NewPassword123!"
        }, CancellationToken.None);

        // Assert
        var ex = await Should.ThrowAsync<InvalidOperationException>(act);
        ex.Message.ShouldBe(RecoveryCodeResetPasswordCommandHandler.InvalidRequestMessage);
    }

    [Fact(DisplayName = "When the account identifier is unknown, the handler throws the same generic message.")]
    public async Task Handle_UnknownUser_ThrowsGenericMessage()
    {
        // Arrange
        var repository = new Mock<IRecoveryCodeResetPasswordRepository>();
        repository.Setup(item => item.FindUserByEmailOrUsernameAsync("missing@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        var handler = CreateHandler(repository.Object, Mock.Of<IRecoveryCodeRepository>(), new Mock<IPasswordHasher>());

        // Act
        var act = () => handler.Handle(new RecoveryCodeResetPasswordCommand
        {
            EmailOrUsername = "missing@test.com",
            RecoveryCode = "AAAA-BBBB",
            NewPassword = "NewPassword123!"
        }, CancellationToken.None);

        // Assert
        var ex = await Should.ThrowAsync<InvalidOperationException>(act);
        ex.Message.ShouldBe(RecoveryCodeResetPasswordCommandHandler.InvalidRequestMessage);
    }

    [Fact(DisplayName = "When the recovery code is valid, the handler stores the new password and revokes sessions.")]
    public async Task Handle_ValidCode_ResetsPassword()
    {
        // Arrange
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@test.com",
            Username = "user",
            PasswordHash = "old-hash",
            RequiresPasswordChange = true
        };
        var service = CreateRecoveryService();
        var generated = service.CreateBatchEntities(user.Id, user.Id, DateTime.UtcNow);
        var repository = new Mock<IRecoveryCodeResetPasswordRepository>();
        repository.Setup(item => item.FindUserByEmailOrUsernameAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var codes = new Mock<IRecoveryCodeRepository>();
        codes.Setup(item => item.GetUnusedCodesForUserAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(generated.Entities);
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(item => item.GenerateSalt()).Returns("salt");
        hasher.Setup(item => item.HashPassword("NewPassword123!", "salt")).Returns("new-hash");
        var handler = CreateHandler(repository.Object, codes.Object, hasher, service);

        // Act
        await handler.Handle(new RecoveryCodeResetPasswordCommand
        {
            EmailOrUsername = user.Email,
            RecoveryCode = generated.PlaintextCodes[0],
            NewPassword = "NewPassword123!",
            Client = new PolyBucket.Email.ClientRequestInfo("203.0.113.4", "test")
        }, CancellationToken.None);

        // Assert
        user.PasswordHash.ShouldBe("new-hash");
        user.RequiresPasswordChange.ShouldBeFalse();
        user.EmailVerifiedAt.ShouldNotBeNull();
        generated.Entities[0].IsUsed.ShouldBeTrue();
        repository.Verify(item => item.RevokeAllRefreshTokensForUserAsync(user.Id, "Password reset via recovery code", "203.0.113.4"), Times.Once);
        repository.Verify(item => item.InvalidateOutstandingPasswordResetTokensAsync(user.Email, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static RecoveryCodeResetPasswordCommandHandler CreateHandler(
        IRecoveryCodeResetPasswordRepository repository,
        IRecoveryCodeRepository codes,
        Mock<IPasswordHasher> hasher,
        IRecoveryCodeService? recoveryService = null)
    {
        return new RecoveryCodeResetPasswordCommandHandler(
            repository,
            codes,
            recoveryService ?? CreateRecoveryService(),
            hasher.Object,
            Mock.Of<IAccountEmailService>(),
            TimeProvider.System,
            Mock.Of<ILogger<RecoveryCodeResetPasswordCommandHandler>>());
    }

    private static RecoveryCodeService CreateRecoveryService()
    {
        return new RecoveryCodeService(
            Microsoft.Extensions.Options.Options.Create(new PolyBucket.Api.Features.Authentication.Domain.RecoveryCodeSettings()),
            new RecoveryCodeProtector(new EphemeralDataProtectionProvider()));
    }
}
