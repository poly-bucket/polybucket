using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.RenewPeerToken.Domain;
using PolyBucket.Api.Features.Federation.RenewPeerToken.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.RenewPeerToken;

public class RenewPeerTokenControllerTests
{
    private readonly Mock<IRenewPeerTokenService> _service = new();

    private RenewPeerTokenController CreateController(string? authorization = null)
    {
        var controller = new RenewPeerTokenController(_service.Object);
        var context = new DefaultHttpContext();
        if (authorization != null)
        {
            context.Request.Headers.Authorization = authorization;
        }

        controller.ControllerContext = new ControllerContext { HttpContext = context };
        return controller;
    }

    [Fact(DisplayName = "Renew passes the request and the Authorization header to the service.")]
    public async Task Renew_ForwardsRequestAndAuthorizationHeader()
    {
        // Arrange
        var request = new RenewPeerTokenRequest { Token = "new-token" };
        _service.Setup(s => s.RenewAsync(request, "Bearer peer-jwt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OkObjectResult(new RenewPeerTokenResponse()));
        var controller = CreateController("Bearer peer-jwt");

        // Act
        var result = await controller.Renew(request);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
        _service.Verify(s => s.RenewAsync(request, "Bearer peer-jwt", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Renew returns the Unauthorized result from the service when no header is sent.")]
    public async Task Renew_NoAuthorizationHeader_ReturnsUnauthorized()
    {
        // Arrange
        _service.Setup(s => s.RenewAsync(It.IsAny<RenewPeerTokenRequest>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UnauthorizedObjectResult("Valid federation token required"));
        var controller = CreateController();

        // Act
        var result = await controller.Renew(new RenewPeerTokenRequest { Token = "new-token" });

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "Renew returns the Bad Request result from the service when the token is invalid.")]
    public async Task Renew_InvalidToken_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.RenewAsync(It.IsAny<RenewPeerTokenRequest>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BadRequestObjectResult("Token is required"));
        var controller = CreateController("Bearer peer-jwt");

        // Act
        var result = await controller.Renew(new RenewPeerTokenRequest());

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "Renew returns the Not Found result from the service when the peer row is missing.")]
    public async Task Renew_MissingInstance_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.RenewAsync(It.IsAny<RenewPeerTokenRequest>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NotFoundObjectResult("Federated instance not found"));
        var controller = CreateController("Bearer peer-jwt");

        // Act
        var result = await controller.Renew(new RenewPeerTokenRequest { Token = "new-token" });

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }
}
