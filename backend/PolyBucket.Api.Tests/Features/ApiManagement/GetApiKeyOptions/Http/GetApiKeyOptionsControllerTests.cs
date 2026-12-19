using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Api.Features.ApiManagement.GetApiKeyOptions.Domain;
using PolyBucket.Api.Features.ApiManagement.GetApiKeyOptions.Http;
using Shouldly;
using System.Security.Claims;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.GetApiKeyOptions.Http;

public class GetApiKeyOptionsControllerTests
{
    private readonly Mock<IGetApiKeyOptionsService> _service = new();

    [Fact(DisplayName = "When the user is unauthenticated, GetApiKeyOptions returns Unauthorized.")]
    public async Task GetApiKeyOptions_Unauthenticated_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new GetApiKeyOptionsController(_service.Object);

        // Act
        var result = await controller.GetApiKeyOptions(CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedResult>();
    }

    [Fact(DisplayName = "When the user is authenticated, GetApiKeyOptions returns Ok.")]
    public async Task GetApiKeyOptions_Authenticated_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var controller = new GetApiKeyOptionsController(_service.Object)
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
        _service.Setup(s => s.GetForUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiKeyUserOptions(true, ApiKeyAuthLevel.Read, []));

        // Act
        var result = await controller.GetApiKeyOptions(CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
    }
}