using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ApiManagement.CreateApiKey.Domain;
using PolyBucket.Api.Features.ApiManagement.CreateApiKey.Http;
using Shouldly;
using System.Security.Claims;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.CreateApiKey.Http;

public class CreateApiKeyControllerTests
{
    private readonly Mock<ICreateApiKeyService> _service = new();

    [Fact(DisplayName = "When the user is unauthenticated, CreateApiKey returns Unauthorized.")]
    public async Task CreateApiKey_Unauthenticated_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new CreateApiKeyController(_service.Object);

        // Act
        var result = await controller.CreateApiKey(new CreateApiKeyRequestDto { Name = "k", Scopes = ["catalog.read"] }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<UnauthorizedResult>();
        _service.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "When the service returns an error, CreateApiKey returns BadRequest.")]
    public async Task CreateApiKey_ServiceError_ReturnsBadRequest()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var controller = new CreateApiKeyController(_service.Object)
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
        _service.Setup(s => s.CreateAsync(userId, It.IsAny<CreateApiKeyCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreateApiKeyResult(null, "Name is required.", false));

        // Act
        var result = await controller.CreateApiKey(new CreateApiKeyRequestDto { Name = " ", Scopes = ["catalog.read"] }, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the service succeeds, CreateApiKey returns Created.")]
    public async Task CreateApiKey_Success_ReturnsCreated()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var keyId = Guid.NewGuid();
        var controller = new CreateApiKeyController(_service.Object)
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
        var response = new CreateApiKeyResponse(
            keyId,
            "Agent",
            "abc",
            "secret",
            "pb_abc.secret",
            ["catalog.read"],
            ["api.read.access"],
            null,
            1000,
            10000,
            DateTime.UtcNow);
        _service.Setup(s => s.CreateAsync(userId, It.IsAny<CreateApiKeyCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreateApiKeyResult(response, null, false));

        // Act
        var result = await controller.CreateApiKey(new CreateApiKeyRequestDto { Name = "Agent", Scopes = ["catalog.read"] }, CancellationToken.None);

        // Assert
        var created = result.ShouldBeOfType<CreatedResult>();
        created.Value.ShouldBeOfType<CreateApiKeyResponseDto>();
    }
}