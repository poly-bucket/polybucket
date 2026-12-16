using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetOAuthAuthorizationUrl.Domain;
using PolyBucket.Api.Features.Plugins.GetOAuthAuthorizationUrl.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetOAuthAuthorizationUrl;

public class GetOAuthAuthorizationUrlControllerTests
{
    [Fact(DisplayName = "When the provider is missing, GetAuthorizationUrl returns NotFound.")]
    public void GetAuthorizationUrl_MissingProvider_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IGetOAuthAuthorizationUrlService>();
        service.Setup(s => s.GetAuthorizationUrl("missing", "https://app.test/cb", null))
            .Returns(new GetOAuthAuthorizationUrlOutcome { Status = OAuthAuthorizationUrlStatus.NotFound });
        var controller = new GetOAuthAuthorizationUrlController(service.Object);

        // Act
        var result = controller.GetAuthorizationUrl("missing", "https://app.test/cb", null);

        // Assert
        result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the redirect URI is blank, GetAuthorizationUrl returns BadRequest.")]
    public void GetAuthorizationUrl_BlankRedirect_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IGetOAuthAuthorizationUrlService>();
        service.Setup(s => s.GetAuthorizationUrl("discord", " ", null))
            .Returns(new GetOAuthAuthorizationUrlOutcome { Status = OAuthAuthorizationUrlStatus.BadRequest });
        var controller = new GetOAuthAuthorizationUrlController(service.Object);

        // Act
        var result = controller.GetAuthorizationUrl("discord", " ", null);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the provider is registered, GetAuthorizationUrl returns Ok.")]
    public void GetAuthorizationUrl_Registered_ReturnsOk()
    {
        // Arrange
        var response = new OAuthAuthorizationUrlResponse { AuthorizationUrl = "https://example.com/oauth/authorize?client_id=example", State = "abc" };
        var service = new Mock<IGetOAuthAuthorizationUrlService>();
        service.Setup(s => s.GetAuthorizationUrl("discord", "https://app.test/cb", "abc"))
            .Returns(new GetOAuthAuthorizationUrlOutcome { Status = OAuthAuthorizationUrlStatus.Ok, Response = response });
        var controller = new GetOAuthAuthorizationUrlController(service.Object);

        // Act
        var result = controller.GetAuthorizationUrl("discord", "https://app.test/cb", "abc");

        // Assert
        result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(response);
    }
}
