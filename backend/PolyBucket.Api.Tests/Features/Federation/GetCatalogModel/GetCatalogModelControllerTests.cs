using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.GetCatalogModel.Domain;
using PolyBucket.Api.Features.Federation.GetCatalogModel.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalogModel;

public class GetCatalogModelControllerTests
{
    private readonly Mock<IGetCatalogModelService> _service = new();

    private GetCatalogModelController CreateController(string? authorization = null)
    {
        var controller = new GetCatalogModelController(_service.Object);
        var httpContext = new DefaultHttpContext();
        if (authorization != null)
        {
            httpContext.Request.Headers.Authorization = authorization;
        }

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        return controller;
    }

    [Fact(DisplayName = "GetCatalogModel forwards the model id and authorization header and returns the service result.")]
    public async Task GetCatalogModel_ForwardsIdAndAuth_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.GetModelAsync(modelId, "Bearer peer-jwt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OkObjectResult(new CatalogModelDto { Id = modelId.ToString(), Name = "Gear" }));
        var controller = CreateController("Bearer peer-jwt");

        // Act
        var result = await controller.GetCatalogModel(modelId);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBeOfType<CatalogModelDto>().Name.ShouldBe("Gear");
        _service.Verify(s => s.GetModelAsync(modelId, "Bearer peer-jwt", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "GetCatalogModel passes a null authorization header when none is sent and returns 401 from the service.")]
    public async Task GetCatalogModel_NoAuthorization_ReturnsUnauthorized()
    {
        // Arrange
        _service.Setup(s => s.GetModelAsync(It.IsAny<Guid>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UnauthorizedObjectResult("Valid federation token required"));
        var controller = CreateController();

        // Act
        var result = await controller.GetCatalogModel(Guid.NewGuid());

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "GetCatalogModel returns 404 when the service cannot find a public local model.")]
    public async Task GetCatalogModel_ModelMissing_ReturnsNotFound()
    {
        // Arrange
        _service.Setup(s => s.GetModelAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NotFoundObjectResult("Model not found"));
        var controller = CreateController("Bearer peer-jwt");

        // Act
        var result = await controller.GetCatalogModel(Guid.NewGuid());

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }
}
