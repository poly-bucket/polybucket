using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ApiManagement.ListApiKeys.Domain;
using PolyBucket.Api.Features.ApiManagement.ListApiKeys.Http;
using Shouldly;
using System.Security.Claims;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.ListApiKeys.Http;

public class ListApiKeysControllerTests
{
    private readonly Mock<IListApiKeysService> _service = new();

    [Fact(DisplayName = "When the user is unauthenticated, ListApiKeys returns Unauthorized.")]
    public async Task ListApiKeys_Unauthenticated_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new ListApiKeysController(_service.Object);

        // Act
        var result = await controller.ListApiKeys(CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedResult>();
    }

    [Fact(DisplayName = "When the user is authenticated, ListApiKeys returns Ok.")]
    public async Task ListApiKeys_Authenticated_ReturnsOk()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var controller = new ListApiKeysController(_service.Object)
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
        _service.Setup(s => s.ListForUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ApiKeyListItem>());

        // Act
        var result = await controller.ListApiKeys(CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
    }
}