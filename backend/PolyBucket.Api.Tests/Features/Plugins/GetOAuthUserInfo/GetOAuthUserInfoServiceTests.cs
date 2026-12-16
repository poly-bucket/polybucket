using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetOAuthUserInfo.Domain;
using PolyBucket.Api.Features.Plugins.GetOAuthUserInfo.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetOAuthUserInfo;

public class GetOAuthUserInfoServiceTests
{
    [Fact(DisplayName = "When the provider name is blank, GetUserInfo returns BadRequest.")]
    public async Task GetUserInfo_BlankProvider_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = await service.GetUserInfoAsync(" ", "token");

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When the access token is blank, GetUserInfo returns BadRequest.")]
    public async Task GetUserInfo_BlankToken_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = await service.GetUserInfoAsync("discord", " ");

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When the provider is not registered, GetUserInfo returns NotFound.")]
    public async Task GetUserInfo_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        var service = Service(out _, registered: false);

        // Act
        var result = await service.GetUserInfoAsync("discord", "token");

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.NotFound);
    }

    [Fact(DisplayName = "When the provider is registered, GetUserInfo returns the profile.")]
    public async Task GetUserInfo_Registered_ReturnsOk()
    {
        // Arrange
        var service = Service(out var repository, registered: true);
        var info = new OAuthUserInfo { Id = "1" };
        repository.Setup(r => r.GetUserInfoAsync("discord", "token")).ReturnsAsync(info);

        // Act
        var result = await service.GetUserInfoAsync("discord", "token");

        // Assert
        result.Status.ShouldBe(OAuthRequestStatus.Ok);
        result.Value.ShouldBe(info);
    }

    private static GetOAuthUserInfoService Service(out Mock<IGetOAuthUserInfoRepository> repository, bool registered)
    {
        repository = new Mock<IGetOAuthUserInfoRepository>();
        repository.Setup(r => r.IsProviderRegistered(It.IsAny<string>())).Returns(registered);
        return new GetOAuthUserInfoService(repository.Object);
    }
}
