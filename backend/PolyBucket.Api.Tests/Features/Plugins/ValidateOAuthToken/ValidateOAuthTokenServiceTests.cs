using Moq;
using PolyBucket.Api.Features.Plugins.GetOAuthUserInfo.Domain;
using PolyBucket.Api.Features.Plugins.ValidateOAuthToken.Domain;
using PolyBucket.Api.Features.Plugins.ValidateOAuthToken.Http;
using PolyBucket.Api.Features.Plugins.ValidateOAuthToken.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.ValidateOAuthToken;

public class ValidateOAuthTokenServiceTests
{
    [Fact(DisplayName = "When the provider name is blank, Validate returns BadRequest.")]
    public async Task Validate_BlankProvider_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = await service.ValidateAsync(" ", new OAuthValidateRequest { AccessToken = "token" });

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When the access token is blank, Validate returns BadRequest.")]
    public async Task Validate_BlankToken_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = await service.ValidateAsync("discord", new OAuthValidateRequest { AccessToken = " " });

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When the provider is not registered, Validate returns NotFound.")]
    public async Task Validate_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        var service = Service(out _, registered: false);

        // Act
        var result = await service.ValidateAsync("discord", new OAuthValidateRequest { AccessToken = "token" });

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.NotFound);
    }

    [Fact(DisplayName = "When the repository rejects the token, Validate returns Ok with false.")]
    public async Task Validate_RejectedToken_ReturnsFalse()
    {
        // Arrange
        var service = Service(out var repository, registered: true);
        repository.Setup(r => r.ValidateTokenAsync("discord", "token")).ReturnsAsync(false);

        // Act
        var result = await service.ValidateAsync("discord", new OAuthValidateRequest { AccessToken = "token" });

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.Ok);
        result.Value.ShouldBeFalse();
    }

    private static ValidateOAuthTokenService Service(out Mock<IValidateOAuthTokenRepository> repository, bool registered)
    {
        repository = new Mock<IValidateOAuthTokenRepository>();
        repository.Setup(r => r.IsProviderRegistered(It.IsAny<string>())).Returns(registered);
        return new ValidateOAuthTokenService(repository.Object);
    }
}
