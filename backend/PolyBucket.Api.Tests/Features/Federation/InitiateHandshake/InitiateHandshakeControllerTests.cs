using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.InitiateHandshake.Domain;
using PolyBucket.Api.Features.Federation.InitiateHandshake.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.InitiateHandshake;

public class InitiateHandshakeControllerTests
{
    private readonly Mock<IInitiateHandshakeService> _service = new();

    [Fact(DisplayName = "Initiate forwards bad request results from the service.")]
    public async Task Initiate_WhenInvalid_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.InitiateHandshakeAsync(It.IsAny<InitiateHandshakeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BadRequestObjectResult("bad"));
        var controller = new InitiateHandshakeController(_service.Object);

        // Act
        var result = await controller.InitiateHandshake(new InitiateHandshakeRequest());

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "Initiate forwards unprocessable entity from verification failures.")]
    public async Task Initiate_WhenVerificationFails_Returns422()
    {
        // Arrange
        _service.Setup(s => s.InitiateHandshakeAsync(It.IsAny<InitiateHandshakeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UnprocessableEntityObjectResult("Could not verify remote instance as a valid PolyBucket instance"));
        var controller = new InitiateHandshakeController(_service.Object);

        // Act
        var result = await controller.InitiateHandshake(new InitiateHandshakeRequest
        {
            InitiatorUrl = "https://peer.example.com",
            InitiatorName = "Peer",
            InviteCode = "bad"
        });

        // Assert
        result.Result.ShouldBeOfType<UnprocessableEntityObjectResult>();
    }
}
