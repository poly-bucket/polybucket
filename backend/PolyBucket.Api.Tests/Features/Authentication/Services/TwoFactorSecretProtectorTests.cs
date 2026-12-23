using Microsoft.AspNetCore.DataProtection;
using PolyBucket.Api.Features.Authentication.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Services;

public class TwoFactorSecretProtectorTests
{
    private readonly ITwoFactorSecretProtector _protector = new TwoFactorSecretProtector(
        new EphemeralDataProtectionProvider());

    [Fact(DisplayName = "When protecting and unprotecting a secret, the original secret is recovered.")]
    public void ProtectSecret_RoundTrip_ReturnsOriginal()
    {
        // Arrange
        const string secret = "JBSWY3DPEHPK3PXP";

        // Act
        var protectedSecret = _protector.ProtectSecret(secret);
        var unprotected = _protector.UnprotectSecret(protectedSecret);

        // Assert
        protectedSecret.ShouldStartWith(TwoFactorSecretProtector.Prefix);
        _protector.IsProtected(protectedSecret).ShouldBeTrue();
        unprotected.ShouldBe(secret);
    }

    [Fact(DisplayName = "When unprotecting a legacy plaintext secret, the value is returned unchanged.")]
    public void UnprotectSecret_LegacyPlaintext_Passthrough()
    {
        // Arrange
        const string legacy = "JBSWY3DPEHPK3PXP";

        // Act
        var result = _protector.UnprotectSecret(legacy);

        // Assert
        _protector.IsProtected(legacy).ShouldBeFalse();
        result.ShouldBe(legacy);
    }
}