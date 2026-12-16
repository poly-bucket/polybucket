using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetOAuthUserInfo.Domain;
using PolyBucket.Api.Features.Plugins.ValidateOAuthToken.Domain;
using PolyBucket.Api.Features.Plugins.ValidateOAuthToken.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.ValidateOAuthToken;

public class ValidateOAuthTokenControllerTests
{
    [Fact(DisplayName = "When the access token is blank, ValidateToken returns BadRequest.")]
    public async Task ValidateToken_BlankToken_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IValidateOAuthTokenService>();
        service.Setup(s => s.ValidateAsync("discord", It.IsAny<OAuthValidateRequest>()))
            .ReturnsAsync(new OAuthSimpleOutcome<bool> { Status = OAuthRequestStatus.BadRequest });
        var controller = new ValidateOAuthTokenController(service.Object);

        // Act
        var result = await controller.ValidateToken("discord", new OAuthValidateRequest { AccessToken = " " });

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the provider is missing, ValidateToken returns NotFound.")]
    public async Task ValidateToken_MissingProvider_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IValidateOAuthTokenService>();
        service.Setup(s => s.ValidateAsync("missing", It.IsAny<OAuthValidateRequest>()))
            .ReturnsAsync(new OAuthSimpleOutcome<bool> { Status = OAuthRequestStatus.NotFound });
        var controller = new ValidateOAuthTokenController(service.Object);

        // Act
        var result = await controller.ValidateToken("missing", new OAuthValidateRequest { AccessToken = "token" });

        // Assert
        result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the token is checked, ValidateToken returns Ok.")]
    public async Task ValidateToken_Checked_ReturnsOk()
    {
        // Arrange
        var service = new Mock<IValidateOAuthTokenService>();
        service.Setup(s => s.ValidateAsync("discord", It.IsAny<OAuthValidateRequest>()))
            .ReturnsAsync(new OAuthSimpleOutcome<bool> { Status = OAuthRequestStatus.Ok, Value = false });
        var controller = new ValidateOAuthTokenController(service.Object);

        // Act
        var result = await controller.ValidateToken("discord", new OAuthValidateRequest { AccessToken = "token" });

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }
}
