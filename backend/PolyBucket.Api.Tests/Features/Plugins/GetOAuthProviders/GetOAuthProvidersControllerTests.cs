using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.GetOAuthProviders.Domain;
using PolyBucket.Api.Features.Plugins.GetOAuthProviders.Http;
using PolyBucket.Api.Features.Plugins.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetOAuthProviders;

public class GetOAuthProvidersControllerTests
{
    [Fact(DisplayName = "When no OAuth providers are registered, GetOAuthProviders returns Ok with an empty list.")]
    public void GetOAuthProviders_Empty_ReturnsOk()
    {
        // Arrange
        var service = new Mock<IGetOAuthProvidersService>();
        service.Setup(s => s.GetProviders()).Returns(new List<OAuthProviderInfo>());
        var controller = new GetOAuthProvidersController(service.Object);

        // Act
        var result = controller.GetOAuthProviders();

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBeAssignableTo<List<OAuthProviderInfo>>().ShouldBeEmpty();
    }
}
