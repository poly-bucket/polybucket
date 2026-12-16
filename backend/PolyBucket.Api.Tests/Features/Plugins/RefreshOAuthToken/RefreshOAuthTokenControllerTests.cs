using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetOAuthUserInfo.Domain;
using PolyBucket.Api.Features.Plugins.RefreshOAuthToken.Domain;
using PolyBucket.Api.Features.Plugins.RefreshOAuthToken.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.RefreshOAuthToken;

public class RefreshOAuthTokenControllerTests
{
    [Fact(DisplayName = "When the provider is missing, RefreshToken returns NotFound.")]
    public async Task RefreshToken_MissingProvider_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IRefreshOAuthTokenService>();
        service.Setup(s => s.RefreshAsync("missing", It.IsAny<OAuthRefreshRequest>()))
            .ReturnsAsync(new OAuthSimpleOutcome<OAuthTokenRefreshResult> { Status = OAuthRequestStatus.NotFound });
        var controller = new RefreshOAuthTokenController(service.Object);

        // Act
        var result = await controller.RefreshToken("missing", new OAuthRefreshRequest { RefreshToken = "refresh" });

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When refresh fails, RefreshToken returns BadRequest with the result.")]
    public async Task RefreshToken_Failure_ReturnsResult()
    {
        // Arrange
        var failure = new OAuthTokenRefreshResult { Success = false, Error = "invalid_grant" };
        var service = new Mock<IRefreshOAuthTokenService>();
        service.Setup(s => s.RefreshAsync("discord", It.IsAny<OAuthRefreshRequest>()))
            .ReturnsAsync(new OAuthSimpleOutcome<OAuthTokenRefreshResult> { Status = OAuthRequestStatus.BadRequest, Value = failure });
        var controller = new RefreshOAuthTokenController(service.Object);

        // Act
        var result = await controller.RefreshToken("discord", new OAuthRefreshRequest { RefreshToken = "refresh" });

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe(failure);
    }
}
