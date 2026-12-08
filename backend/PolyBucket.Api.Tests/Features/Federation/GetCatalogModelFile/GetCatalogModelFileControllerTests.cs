using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.GetCatalogModelFile.Domain;
using PolyBucket.Api.Features.Federation.GetCatalogModelFile.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalogModelFile;

public class GetCatalogModelFileControllerTests
{
    private readonly Mock<IGetCatalogModelFileService> _service = new();

    [Fact(DisplayName = "GetCatalogModelFile forwards authorization header and returns service result.")]
    public async Task GetCatalogModelFile_ForwardsAuthAndReturnsFileResult()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var stream = new MemoryStream(Encoding.UTF8.GetBytes("solid cube"));
        _service.Setup(s => s.GetFileAsync(modelId, fileId, "Bearer peer-jwt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FileStreamResult(stream, "model/stl"));

        var controller = new GetCatalogModelFileController(_service.Object);
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.Authorization = "Bearer peer-jwt";
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Act
        var result = await controller.GetCatalogModelFile(modelId, fileId);

        // Assert
        var fileResult = result.ShouldBeOfType<FileStreamResult>();
        fileResult.ContentType.ShouldBe("model/stl");
    }

    [Fact(DisplayName = "GetCatalogModelFile returns 401 when service rejects unauthorized caller.")]
    public async Task GetCatalogModelFile_WhenUnauthorized_Returns401()
    {
        // Arrange
        _service.Setup(s => s.GetFileAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UnauthorizedObjectResult("Valid federation token required"));

        var controller = new GetCatalogModelFileController(_service.Object);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

        // Act
        var result = await controller.GetCatalogModelFile(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
    }
}
