using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.PreviewFederationPeer.Domain;
using PolyBucket.Api.Features.Federation.PreviewFederationPeer.Http;
using PolyBucket.Api.Features.Federation.Services;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.PreviewFederationPeer;

public class PreviewFederationPeerServiceTests
{
    [Fact(DisplayName = "Preview returns 400 when remote URL is blank.")]
    public async Task Preview_MissingUrl_Returns400()
    {
        // Arrange
        var service = CreateService(new WellKnownFetchResult(true, null));

        // Act
        var result = await service.PreviewAsync(new PreviewFederationPeerRequest { RemoteUrl = " " });

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "Preview returns 400 when remote URL is not HTTPS.")]
    public async Task Preview_HttpUrl_Returns400()
    {
        // Arrange
        var service = CreateService(new WellKnownFetchResult(true, null));

        // Act
        var result = await service.PreviewAsync(new PreviewFederationPeerRequest
        {
            RemoteUrl = "http://remote.example.com"
        });

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "Preview returns 422 when well-known is invalid.")]
    public async Task Preview_InvalidWellKnown_Returns422()
    {
        // Arrange
        var service = CreateService(new WellKnownFetchResult(false, "Document HTTP 404"));

        // Act
        var result = await service.PreviewAsync(new PreviewFederationPeerRequest
        {
            RemoteUrl = "https://remote.example.com"
        });

        // Assert
        result.Result.ShouldBeOfType<UnprocessableEntityObjectResult>();
    }

    [Fact(DisplayName = "Preview returns identity when well-known is valid.")]
    public async Task Preview_ValidWellKnown_ReturnsOk()
    {
        // Arrange
        var service = CreateService(new WellKnownFetchResult(
            true,
            null,
            "Remote Node",
            "PolyBucket",
            true));

        // Act
        var result = await service.PreviewAsync(new PreviewFederationPeerRequest
        {
            RemoteUrl = "https://remote.example.com/"
        });

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<PreviewFederationPeerResponse>();
        body.RemoteUrl.ShouldBe("https://remote.example.com");
        body.InstanceName.ShouldBe("Remote Node");
        body.Software.ShouldBe("PolyBucket");
        body.FederationEnabled.ShouldBeTrue();
    }

    private static PreviewFederationPeerService CreateService(WellKnownFetchResult wellKnownResult)
    {
        var wellKnown = new Mock<IFederationWellKnownClient>();
        wellKnown.Setup(w => w.FetchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(wellKnownResult);
        return new PreviewFederationPeerService(wellKnown.Object, new FederationRemoteUrlPolicy());
    }
}