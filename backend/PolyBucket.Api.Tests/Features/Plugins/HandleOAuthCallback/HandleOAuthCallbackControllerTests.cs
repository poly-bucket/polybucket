using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.HandleOAuthCallback.Domain;
using PolyBucket.Api.Features.Plugins.HandleOAuthCallback.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.HandleOAuthCallback;

public class HandleOAuthCallbackControllerTests
{
    [Fact(DisplayName = "When the provider is missing, HandleCallback returns NotFound.")]
    public async Task HandleCallback_MissingProvider_ReturnsNotFound()
    {
        // Arrange
        var service = new Mock<IHandleOAuthCallbackService>();
        service.Setup(s => s.HandleAsync("missing", It.IsAny<OAuthCallbackRequest>()))
            .ReturnsAsync(new HandleOAuthCallbackOutcome { Status = HandleOAuthCallbackStatus.NotFound, ErrorBody = new { message = "missing" } });
        var controller = new HandleOAuthCallbackController(service.Object);

        // Act
        var result = await controller.HandleCallback("missing", new OAuthCallbackRequest { Code = "code", RedirectUri = "https://app.test/cb" });

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "When authorization fails, HandleCallback returns BadRequest with the result.")]
    public async Task HandleCallback_Failure_ReturnsResult()
    {
        // Arrange
        var failure = new OAuthAuthorizationResult { Success = false, Error = "access_denied" };
        var service = new Mock<IHandleOAuthCallbackService>();
        service.Setup(s => s.HandleAsync("discord", It.IsAny<OAuthCallbackRequest>()))
            .ReturnsAsync(new HandleOAuthCallbackOutcome { Status = HandleOAuthCallbackStatus.BadRequest, Result = failure });
        var controller = new HandleOAuthCallbackController(service.Object);

        // Act
        var result = await controller.HandleCallback("discord", new OAuthCallbackRequest { Code = "code", RedirectUri = "https://app.test/cb" });

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe(failure);
    }

    [Fact(DisplayName = "When authorization succeeds, HandleCallback returns Ok without a client secret.")]
    public async Task HandleCallback_Success_ReturnsOk()
    {
        // Arrange
        var success = new OAuthAuthorizationResult { Success = true, AccessToken = "token" };
        var service = new Mock<IHandleOAuthCallbackService>();
        service.Setup(s => s.HandleAsync("discord", It.IsAny<OAuthCallbackRequest>()))
            .ReturnsAsync(new HandleOAuthCallbackOutcome { Status = HandleOAuthCallbackStatus.Ok, Result = success });
        var controller = new HandleOAuthCallbackController(service.Object);

        // Act
        var result = await controller.HandleCallback("discord", new OAuthCallbackRequest { Code = "code", RedirectUri = "https://app.test/cb" });

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<OAuthAuthorizationResult>();
        body.AccessToken.ShouldBe("token");
        typeof(OAuthAuthorizationResult).GetProperty("ClientSecret").ShouldBeNull();
    }
}
