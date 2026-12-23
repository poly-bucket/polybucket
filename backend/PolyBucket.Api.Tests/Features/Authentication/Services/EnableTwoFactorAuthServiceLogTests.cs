using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PolyBucket.Api.Features.Authentication.TwoFactorAuth.EnableTwoFactorAuth.Domain;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Services;

public class EnableTwoFactorAuthServiceLogTests
{
    [Fact(DisplayName = "When validating a valid setup TOTP token, the enable two-factor auth service does not log the token or expected codes.")]
    public async Task ValidateTokenAsync_WithValidToken_DoesNotLogSecrets()
    {
        // Arrange
        var capture = new CapturingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddProvider(capture).SetMinimumLevel(LogLevel.Information);
        });
        var service = new EnableTwoFactorAuthService(
            loggerFactory.CreateLogger<EnableTwoFactorAuthService>(),
            TwoFactorAuthCryptoTestSupport.CreateSecretProtector(),
            TwoFactorAuthCryptoTestSupport.CreateBackupCodeService());
        var userId = Guid.NewGuid();
        var twoFactorAuth = new PolyBucket.Database.Entities.Authentication.TwoFactorAuth
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SecretKey = "JBSWY3DPEHPK3PXP",
            IsEnabled = false
        };
        var token = TotpTestHelper.GenerateCurrentTotp(twoFactorAuth.SecretKey);

        // Act
        var result = await service.ValidateTokenAsync(twoFactorAuth, token, allowSetupTime: true);

        // Assert
        result.ShouldBeTrue();
        var logs = capture.CombinedText();
        logs.ShouldContain(userId.ToString());
        logs.ShouldContain("IsValid=True");
        logs.ShouldNotContain("ExpectedTokens=");
        logs.ShouldNotContain($"Token={token}");
        logs.ShouldNotContain(token);
    }

    [Fact(DisplayName = "When validating an invalid setup TOTP token, the enable two-factor auth service does not log the submitted token.")]
    public async Task ValidateTokenAsync_WithInvalidToken_DoesNotLogSubmittedToken()
    {
        // Arrange
        var capture = new CapturingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddProvider(capture).SetMinimumLevel(LogLevel.Information);
        });
        var service = new EnableTwoFactorAuthService(
            loggerFactory.CreateLogger<EnableTwoFactorAuthService>(),
            TwoFactorAuthCryptoTestSupport.CreateSecretProtector(),
            TwoFactorAuthCryptoTestSupport.CreateBackupCodeService());
        var userId = Guid.NewGuid();
        var twoFactorAuth = new PolyBucket.Database.Entities.Authentication.TwoFactorAuth
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SecretKey = "JBSWY3DPEHPK3PXP",
            IsEnabled = false
        };
        const string invalidToken = "000000";

        // Act
        var result = await service.ValidateTokenAsync(twoFactorAuth, invalidToken, allowSetupTime: true);

        // Assert
        result.ShouldBeFalse();
        var logs = capture.CombinedText();
        logs.ShouldContain(userId.ToString());
        logs.ShouldContain("IsValid=False");
        logs.ShouldNotContain("ExpectedTokens=");
        logs.ShouldNotContain($"Token={invalidToken}");
        logs.ShouldNotContain(invalidToken);
    }
}