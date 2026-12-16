using Moq;
using PolyBucket.Api.Features.Plugins.GetOAuthAuthorizationUrl.Domain;
using PolyBucket.Api.Features.Plugins.GetOAuthAuthorizationUrl.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetOAuthAuthorizationUrl;

public class GetOAuthAuthorizationUrlServiceTests
{
    [Fact(DisplayName = "When the provider name is blank, GetAuthorizationUrl returns BadRequest.")]
    public void GetAuthorizationUrl_BlankProvider_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: false);

        // Act
        var result = service.GetAuthorizationUrl(" ", "https://app.test/cb", "abc");

        // Assert
        result.Status.ShouldBe(OAuthAuthorizationUrlStatus.BadRequest);
    }

    [Fact(DisplayName = "When the redirect URI is blank, GetAuthorizationUrl returns BadRequest.")]
    public void GetAuthorizationUrl_BlankRedirect_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = service.GetAuthorizationUrl("discord", " ", "abc");

        // Assert
        result.Status.ShouldBe(OAuthAuthorizationUrlStatus.BadRequest);
    }

    [Fact(DisplayName = "When the provider is not registered, GetAuthorizationUrl returns NotFound.")]
    public void GetAuthorizationUrl_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        var service = Service(out _, registered: false);

        // Act
        var result = service.GetAuthorizationUrl("discord", "https://app.test/cb", "abc");

        // Assert
        result.Status.ShouldBe(OAuthAuthorizationUrlStatus.NotFound);
    }

    [Fact(DisplayName = "When the provider is registered, the URL uses the example client id and echoes state.")]
    public void GetAuthorizationUrl_Registered_EchoesState()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = service.GetAuthorizationUrl("discord", "https://app.test/cb", "abc");

        // Assert
        result.Status.ShouldBe(OAuthAuthorizationUrlStatus.Ok);
        result.Response.ShouldNotBeNull();
        result.Response.AuthorizationUrl.ShouldContain("client_id=example");
        result.Response.AuthorizationUrl.ShouldNotContain("client_secret");
        result.Response.State.ShouldBe("abc");
        result.Response.RedirectUri.ShouldBe("https://app.test/cb");
    }

    private static GetOAuthAuthorizationUrlService Service(out Mock<IGetOAuthAuthorizationUrlRepository> repository, bool registered)
    {
        repository = new Mock<IGetOAuthAuthorizationUrlRepository>();
        repository.Setup(r => r.IsProviderRegistered(It.IsAny<string>())).Returns(registered);
        return new GetOAuthAuthorizationUrlService(repository.Object);
    }
}
