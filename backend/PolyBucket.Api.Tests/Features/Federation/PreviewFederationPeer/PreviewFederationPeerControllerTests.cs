using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.PreviewFederationPeer.Domain;
using PolyBucket.Api.Features.Federation.PreviewFederationPeer.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.PreviewFederationPeer;

public class PreviewFederationPeerControllerTests
{
    private readonly Mock<IPreviewFederationPeerService> _service = new();

    [Fact(DisplayName = "Preview returns service result.")]
    public async Task Preview_ReturnsServiceResult()
    {
        // Arrange
        var expected = new PreviewFederationPeerResponse
        {
            RemoteUrl = "https://remote.example.com",
            InstanceName = "Remote Node",
            Software = "PolyBucket",
            FederationEnabled = true
        };
        _service.Setup(s => s.PreviewAsync(It.IsAny<PreviewFederationPeerRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OkObjectResult(expected));
        var controller = new PreviewFederationPeerController(_service.Object);

        // Act
        var result = await controller.Preview(new PreviewFederationPeerRequest
        {
            RemoteUrl = "https://remote.example.com"
        });

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(expected);
    }
}