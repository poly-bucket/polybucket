using Moq;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.HandleOAuthCallback.Domain;
using PolyBucket.Api.Features.Plugins.HandleOAuthCallback.Http;
using PolyBucket.Api.Features.Plugins.HandleOAuthCallback.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.HandleOAuthCallback;

public class HandleOAuthCallbackServiceTests
{
    [Fact(DisplayName = "When the provider name is blank, Handle returns BadRequest.")]
    public async Task Handle_BlankProvider_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = await service.HandleAsync(" ", Request("code", "https://app.test/cb"));

        // Assert
        result.Status.ShouldBe(HandleOAuthCallbackStatus.BadRequest);
    }

    [Fact(DisplayName = "When the code is blank, Handle returns BadRequest.")]
    public async Task Handle_BlankCode_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out var repository, registered: true);

        // Act
        var result = await service.HandleAsync("discord", Request(" ", "https://app.test/cb"));

        // Assert
        result.Status.ShouldBe(HandleOAuthCallbackStatus.BadRequest);
        repository.Verify(r => r.AuthorizeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact(DisplayName = "When the redirect URI is blank, Handle returns BadRequest.")]
    public async Task Handle_BlankRedirect_ReturnsBadRequest()
    {
        // Arrange
        var service = Service(out _, registered: true);

        // Act
        var result = await service.HandleAsync("discord", Request("code", " "));

        // Assert
        result.Status.ShouldBe(HandleOAuthCallbackStatus.BadRequest);
    }

    [Fact(DisplayName = "When the provider is not registered, Handle returns NotFound.")]
    public async Task Handle_UnknownProvider_ReturnsNotFound()
    {
        // Arrange
        var service = Service(out _, registered: false);

        // Act
        var result = await service.HandleAsync("discord", Request("code", "https://app.test/cb"));

        // Assert
        result.Status.ShouldBe(HandleOAuthCallbackStatus.NotFound);
    }

    [Fact(DisplayName = "When authorization fails, Handle returns BadRequest with the result.")]
    public async Task Handle_Failure_ReturnsResult()
    {
        // Arrange
        var service = Service(out var repository, registered: true);
        var failure = new OAuthAuthorizationResult { Success = false, Error = "access_denied" };
        repository.Setup(r => r.AuthorizeAsync("discord", "code", "https://app.test/cb")).ReturnsAsync(failure);

        // Act
        var result = await service.HandleAsync("discord", Request("code", "https://app.test/cb"));

        // Assert
        result.Status.ShouldBe(HandleOAuthCallbackStatus.BadRequest);
        result.Result.ShouldBe(failure);
    }

    [Fact(DisplayName = "When authorization succeeds, Handle returns Ok and the result has no client secret field.")]
    public async Task Handle_Success_ReturnsOk()
    {
        // Arrange
        var service = Service(out var repository, registered: true);
        var success = new OAuthAuthorizationResult { Success = true, AccessToken = "token" };
        repository.Setup(r => r.AuthorizeAsync("discord", "code", "https://app.test/cb")).ReturnsAsync(success);

        // Act
        var result = await service.HandleAsync("discord", Request("code", "https://app.test/cb"));

        // Assert
        result.Status.ShouldBe(HandleOAuthCallbackStatus.Ok);
        result.Result.ShouldBe(success);
        typeof(OAuthAuthorizationResult).GetProperty("ClientSecret").ShouldBeNull();
    }

    private static HandleOAuthCallbackService Service(out Mock<IHandleOAuthCallbackRepository> repository, bool registered)
    {
        repository = new Mock<IHandleOAuthCallbackRepository>();
        repository.Setup(r => r.IsProviderRegistered(It.IsAny<string>())).Returns(registered);
        return new HandleOAuthCallbackService(repository.Object);
    }

    private static OAuthCallbackRequest Request(string code, string redirectUri) =>
        new() { Code = code, RedirectUri = redirectUri };
}
