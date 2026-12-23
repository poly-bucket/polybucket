using Microsoft.AspNetCore.DataProtection;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Database.Entities.Authentication;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Services;

public class TwoFactorBackupCodeServiceTests
{
    private readonly ITwoFactorBackupCodeProtector _protector = new TwoFactorBackupCodeProtector(
        new EphemeralDataProtectionProvider());

    private ITwoFactorBackupCodeService CreateService() => new TwoFactorBackupCodeService(_protector);

    [Fact(DisplayName = "When generating a code, the result is eight digits.")]
    public void GenerateCode_ReturnsEightDigits()
    {
        // Arrange
        var service = CreateService();

        // Act
        var code = service.GenerateCode();

        // Assert
        code.Length.ShouldBe(8);
        code.All(char.IsDigit).ShouldBeTrue();
    }

    [Fact(DisplayName = "When generating a batch, all codes are unique.")]
    public void GenerateUniqueCodes_ReturnsUniqueSet()
    {
        // Arrange
        var service = CreateService();

        // Act
        var codes = service.GenerateUniqueCodes(10);

        // Assert
        codes.Count.ShouldBe(10);
        codes.Distinct().Count().ShouldBe(10);
    }

    [Fact(DisplayName = "When matching a protected stored code, a valid candidate matches.")]
    public void TryMatch_ProtectedStorage_ValidCode()
    {
        // Arrange
        var service = CreateService();
        const string plaintext = "12345678";
        var entity = new BackupCode
        {
            Id = Guid.NewGuid(),
            Code = service.ProtectForStorage(plaintext),
            IsUsed = false
        };

        // Act
        var matched = service.TryMatch(entity, plaintext);

        // Assert
        matched.ShouldBeTrue();
        entity.Code.ShouldNotBe(plaintext);
    }

    [Fact(DisplayName = "When matching a legacy plaintext stored code, a valid candidate matches.")]
    public void TryMatch_LegacyPlaintext_ValidCode()
    {
        // Arrange
        var service = CreateService();
        const string plaintext = "87654321";
        var entity = new BackupCode
        {
            Id = Guid.NewGuid(),
            Code = plaintext,
            IsUsed = false
        };

        // Act
        var matched = service.TryMatch(entity, plaintext);

        // Assert
        matched.ShouldBeTrue();
    }

    [Fact(DisplayName = "When matching an invalid code, no match is returned.")]
    public void TryMatch_InvalidCode_ReturnsFalse()
    {
        // Arrange
        var service = CreateService();
        const string plaintext = "11111111";
        var entity = new BackupCode
        {
            Id = Guid.NewGuid(),
            Code = service.ProtectForStorage(plaintext),
            IsUsed = false
        };

        // Act
        var matched = service.TryMatch(entity, "00000000");

        // Assert
        matched.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a code is already used, matching fails.")]
    public void TryMatch_UsedCode_ReturnsFalse()
    {
        // Arrange
        var service = CreateService();
        const string plaintext = "22222222";
        var entity = new BackupCode
        {
            Id = Guid.NewGuid(),
            Code = plaintext,
            IsUsed = true
        };

        // Act
        var matched = service.TryMatch(entity, plaintext);

        // Assert
        matched.ShouldBeFalse();
    }
}