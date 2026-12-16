using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetOAuthUserInfo.Domain;
using PolyBucket.Api.Features.Plugins.RefreshOAuthToken.Domain;
using PolyBucket.Api.Features.Plugins.RefreshOAuthToken.Http;
using PolyBucket.Api.Features.Plugins.RefreshOAuthToken.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.RefreshOAuthToken;

public class RefreshOAuthTokenServiceTests
{
    [Fact(DisplayName = "When the provider name is blank, Refresh returns BadRequest.")]
    public async Task Refresh_BlankProvider_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = await service.RefreshAsync(" ", new OAuthRefreshRequest { RefreshToken = "refresh" });

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When the refresh token is blank, Refresh returns BadRequest.")]
    public async Task Refresh_BlankToken_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = await service.RefreshAsync("discord", new OAuthRefreshRequest { RefreshToken = " " });

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When the provider is not registered, Refresh returns NotFound.")]
    public async Task Refresh_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        var service = Service(out _, registered: false);

        // Act
        var result = await service.RefreshAsync("discord", new OAuthRefreshRequest { RefreshToken = "refresh" });

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.NotFound);
    }

    [Fact(DisplayName = "When refresh fails, Refresh returns BadRequest with the result.")]
    public async Task Refresh_Failure_ReturnsResult()
    {
        // Arrange
        var service = Service(out var repository, registered: true);
        var failure = new OAuthTokenRefreshResult { Success = false, Error = "invalid_grant" };
        repository.Setup(r => r.RefreshTokenAsync("discord", "refresh")).ReturnsAsync(failure);

        // Act
        var result = await service.RefreshAsync("discord", new OAuthRefreshRequest { RefreshToken = "refresh" });

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.BadRequest);
        result.Value.ShouldBe(failure);
    }

    [Fact(DisplayName = "When refresh succeeds, Refresh returns Ok.")]
    public async Task Refresh_Success_ReturnsOk()
    {
        // Arrange
        var service = Service(out var repository, registered: true);
        var success = new OAuthTokenRefreshResult { Success = true, AccessToken = "next" };
        repository.Setup(r => r.RefreshTokenAsync("discord", "refresh")).ReturnsAsync(success);

        // Act
        var result = await service.RefreshAsync("discord", new OAuthRefreshRequest { RefreshToken = "refresh" });

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.Ok);
        result.Value.ShouldBe(success);
    }

    private static RefreshOAuthTokenService Service(out Mock<IRefreshOAuthTokenRepository> repository, bool registered)
    {
        repository = new Mock<IRefreshOAuthTokenRepository>();
        repository.Setup(r => r.IsProviderRegistered(It.IsAny<string>())).Returns(registered);
        return new RefreshOAuthTokenService(repository.Object);
    }
}
