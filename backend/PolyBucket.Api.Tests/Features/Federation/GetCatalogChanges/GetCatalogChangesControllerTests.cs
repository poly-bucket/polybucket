using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.GetCatalogChanges.Domain;
using PolyBucket.Api.Features.Federation.GetCatalogChanges.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalogChanges;

public class GetCatalogChangesControllerTests
{
    [Fact(DisplayName = "GetChanges forwards since and the Authorization header to the service.")]
    public async Task GetChanges_ForwardsSinceAndAuthorization()
    {
        // Arrange
        var since = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        DateTime? seenSince = null;
        string? seenAuth = null;
        var service = new Mock<IGetCatalogChangesService>();
        service.Setup(s => s.GetChangesAsync(It.IsAny<DateTime>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Callback<DateTime, string?, CancellationToken>((value, auth, _) =>
            {
                seenSince = value;
                seenAuth = auth;
            })
            .ReturnsAsync(new OkObjectResult(new CatalogChangesResponse()));
        var controller = new GetCatalogChangesController(service.Object);
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer peer-token";
        controller.ControllerContext = new ControllerContext { HttpContext = context };

        // Act
        var result = await controller.GetChanges(since);

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>();
        seenSince.ShouldBe(since);
        seenAuth.ShouldBe("Bearer peer-token");
    }

    [Fact(DisplayName = "GetChanges returns 401 when the service rejects the caller.")]
    public async Task GetChanges_WhenUnauthorized_Returns401()
    {
        // Arrange
        var service = new Mock<IGetCatalogChangesService>();
        service.Setup(s => s.GetChangesAsync(It.IsAny<DateTime>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UnauthorizedObjectResult("Valid federation token required"));
        var controller = new GetCatalogChangesController(service.Object);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        // Act
        var result = await controller.GetChanges(DateTime.UtcNow);

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
    }
}
