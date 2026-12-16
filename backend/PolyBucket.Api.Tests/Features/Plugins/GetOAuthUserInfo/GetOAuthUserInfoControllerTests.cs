using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetOAuthUserInfo.Domain;
using PolyBucket.Api.Features.Plugins.GetOAuthUserInfo.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetOAuthUserInfo;

public class GetOAuthUserInfoControllerTests
{
    [Fact(DisplayName = "When the access token is blank, GetUserInfo returns BadRequest.")]
    public async Task GetUserInfo_BlankToken_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IGetOAuthUserInfoService>();
        service.Setup(s => s.GetUserInfoAsync("discord", " "))
            .ReturnsAsync(new OAuthSimpleOutcome<OAuthUserInfo> { Status = OAuthRequestStatus.BadRequest });
        var controller = new GetOAuthUserInfoController(service.Object);

        // Act
        var result = await controller.GetUserInfo("discord", " ");

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the provider is missing, GetUserInfo returns NotFound.")]
    public async Task GetUserInfo_MissingProvider_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IGetOAuthUserInfoService>();
        service.Setup(s => s.GetUserInfoAsync("missing", "token"))
            .ReturnsAsync(new OAuthSimpleOutcome<OAuthUserInfo> { Status = OAuthRequestStatus.NotFound });
        var controller = new GetOAuthUserInfoController(service.Object);

        // Act
        var result = await controller.GetUserInfo("missing", "token");

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When the provider is registered, GetUserInfo returns Ok.")]
    public async Task GetUserInfo_Registered_ReturnsOk()
    {
        // Arrange
        var info = new OAuthUserInfo { Id = "1", Username = "ada" };
        var service = new Mock<IGetOAuthUserInfoService>();
        service.Setup(s => s.GetUserInfoAsync("discord", "token"))
            .ReturnsAsync(new OAuthSimpleOutcome<OAuthUserInfo> { Status = OAuthRequestStatus.Ok, Value = info });
        var controller = new GetOAuthUserInfoController(service.Object);

        // Act
        var result = await controller.GetUserInfo("discord", "token");

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(info);
    }
}
