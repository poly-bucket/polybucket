using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PolyBucket.Api.Features.Authentication.Register.Domain;
using PolyBucket.Api.Features.Authentication.Register.Repository;
using PolyBucket.Api.Features.Authentication.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Register.Domain;

public class RegisterCommandHandlerTests
{
    [Fact(DisplayName = "When the default User role is missing, register throws the configuration message.")]
    public async Task Handle_MissingDefaultRole_Throws()
    {
        // Arrange
        var repository = new Mock<IRegisterRepository>();
        repository.Setup(item => item.IsEmailTakenAsync(It.IsAny<string>())).ReturnsAsync(false);
        repository.Setup(item => item.IsUsernameTakenAsync(It.IsAny<string>())).ReturnsAsync(false);
        repository.Setup(item => item.GetDefaultUserRoleIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);
        var policy = new Mock<IPasswordPolicyService>();
        policy.Setup(item => item.ValidateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((true, string.Empty));
        var gate = new Mock<IUserRegistrationGate>();
        var handler = new RegisterCommandHandler(
            repository.Object,
            Mock.Of<ITokenService>(),
            Mock.Of<IEmailSettingsResolver>(),
            Mock.Of<IAccountEmailService>(),
            gate.Object,
            Mock.Of<IRecoveryCodeProvisioningService>(),
            policy.Object,
            NullLogger<RegisterCommandHandler>.Instance);

        // Act
        var act = () => handler.Handle(new RegisterCommand
        {
            Email = "new@example.com",
            Username = "newuser",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        }, CancellationToken.None);

        // Assert
        var ex = await Should.ThrowAsync<InvalidOperationException>(act);
        ex.Message.ShouldBe("Default User role not found. Please ensure roles are properly configured.");
    }
}
