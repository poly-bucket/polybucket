using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Domain;
using PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Http;
using Shouldly;
using System.Security.Claims;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.RevokeApiKey.Http;

public class RevokeApiKeyControllerTests
{
    private readonly Mock<IRevokeApiKeyService> _service = new();

    [Fact(DisplayName = "When revoke succeeds, RevokeApiKey returns NoContent.")]
    public async Task RevokeApiKey_Success_ReturnsNoContent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var keyId = Guid.NewGuid();
        var controller = new RevokeApiKeyController(_service.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
                        "test"))
                }
            }
        };
        _service.Setup(s => s.RevokeAsync(userId, keyId, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RevokeApiKeyOutcome(RevokeApiKeyOutcomeKind.Success));

        // Act
        var result = await controller.RevokeApiKey(keyId, null, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NoContentResult>();
    }

    [Fact(DisplayName = "When the key is missing, RevokeApiKey returns NotFound.")]
    public async Task RevokeApiKey_NotFound_ReturnsNotFound()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var controller = new RevokeApiKeyController(_service.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
                        "test"))
                }
            }
        };
        _service.Setup(s => s.RevokeAsync(userId, It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RevokeApiKeyOutcome(RevokeApiKeyOutcomeKind.NotFound));

        // Act
        var result = await controller.RevokeApiKey(Guid.NewGuid(), null, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }
}