using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.StartHandshake.Domain;
using PolyBucket.Api.Features.Federation.StartHandshake.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.StartHandshake;

public class StartHandshakeControllerTests
{
    private readonly Mock<IStartHandshakeService> _service = new();

    [Fact(DisplayName = "Start returns service result.")]
    public async Task Start_ReturnsServiceResult()
    {
        // Arrange
        var expected = new StartHandshakeResponse { Status = "Accepted", RemoteUrl = "https://remote.example.com" };
        _service.Setup(s => s.StartAsync(It.IsAny<StartHandshakeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OkObjectResult(expected));
        var controller = new StartHandshakeController(_service.Object);

        // Act
        var result = await controller.Start(new StartHandshakeRequest
        {
            RemoteUrl = "https://remote.example.com",
            RemoteInviteCode = "abc"
        });

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(expected);
    }
}