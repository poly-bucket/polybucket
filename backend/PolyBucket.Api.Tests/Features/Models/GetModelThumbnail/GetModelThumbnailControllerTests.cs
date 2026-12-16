using System;
using System.IO;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Http;
using PolyBucket.Database.Entities.Models.Enums;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelThumbnail;

public class GetModelThumbnailControllerTests
{
    private readonly Mock<IGetModelThumbnailService> _service = new();
    private readonly GetModelThumbnailController _controller;

    public GetModelThumbnailControllerTests()
    {
        _controller = new GetModelThumbnailController(_service.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Fact(DisplayName = "When the cover exists for a public model, the endpoint returns the image with a public cache header.")]
    public async Task GetModelThumbnail_PublicCover_ReturnsImage()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var content = new MemoryStream([1, 2, 3]);
        _service
            .Setup(s => s.GetAsync(modelId, "cover.png", It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetModelThumbnailResult.Ok(content, "image/png", PrivacySettings.Public));

        // Act
        var result = await _controller.GetModelThumbnail(modelId, "cover.png", CancellationToken.None);

        // Assert
        var file = Assert.IsType<FileStreamResult>(result);
        Assert.Equal("image/png", file.ContentType);
        Assert.Equal("public, max-age=86400, immutable", _controller.Response.Headers.CacheControl.ToString());
    }

    [Fact(DisplayName = "When a non-public cover is returned, the endpoint sets a private cache header.")]
    public async Task GetModelThumbnail_PrivateCover_SetsPrivateCache()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var content = new MemoryStream([4, 5, 6]);
        _service
            .Setup(s => s.GetAsync(modelId, "cover.png", It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetModelThumbnailResult.Ok(content, "image/png", PrivacySettings.Private));

        // Act
        var result = await _controller.GetModelThumbnail(modelId, "cover.png", CancellationToken.None);

        // Assert
        Assert.IsType<FileStreamResult>(result);
        Assert.Equal("private, max-age=3600", _controller.Response.Headers.CacheControl.ToString());
    }

    [Fact(DisplayName = "When a stranger requests a private cover, the endpoint returns forbidden.")]
    public async Task GetModelThumbnail_PrivateCover_ReturnsForbidden()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service
            .Setup(s => s.GetAsync(modelId, "cover.png", It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetModelThumbnailResult.Forbidden());

        // Act
        var result = await _controller.GetModelThumbnail(modelId, "cover.png", CancellationToken.None);

        // Assert
        var status = Assert.IsType<StatusCodeResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, status.StatusCode);
    }

    [Fact(DisplayName = "When the file name is not a cover, the endpoint returns not found.")]
    public async Task GetModelThumbnail_UnknownFile_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service
            .Setup(s => s.GetAsync(modelId, "part.stl", It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetModelThumbnailResult.NotFound());

        // Act
        var result = await _controller.GetModelThumbnail(modelId, "part.stl", CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
}
