using PolyBucket.Api.Features.ApiManagement.Authentication;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp.Authentication;

public class ApiKeyCredentialParserTests
{
    [Fact(DisplayName = "TryParse returns true for a valid pb token.")]
    public void TryParse_ValidToken_ReturnsTrue()
    {
        // Arrange
        const string credential = "Bearer pb_pubkey.mysecret";

        // Act
        var ok = ApiKeyCredentialParser.TryParse(credential, out var publicKey, out var secret);

        // Assert
        ok.ShouldBeTrue();
        publicKey.ShouldBe("pubkey");
        secret.ShouldBe("mysecret");
    }

    [Fact(DisplayName = "TryParse returns false for malformed tokens.")]
    public void TryParse_InvalidToken_ReturnsFalse()
    {
        // Arrange
        const string credential = "Bearer not-a-key";

        // Act
        var ok = ApiKeyCredentialParser.TryParse(credential, out _, out _);

        // Assert
        ok.ShouldBeFalse();
    }
}