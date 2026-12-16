using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Files.StreamModelFile.Domain;
using PolyBucket.Api.Features.Files.StreamModelFile.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.StreamModelFile.Http;

public class StreamModelFileControllerTests
{
    private readonly Mock<IStreamModelFileService> _service = new();
    private readonly StreamModelFileController _controller;

    public StreamModelFileControllerTests()
    {
        _controller = new StreamModelFileController(_service.Object);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    [Fact(DisplayName = "When the controller is constructed, it is not null.")]
    public void Controller_IsCreated()
    {
        _controller.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the service returns ModelNotFound, the controller returns 404 and Model not found.")]
    public async Task StreamModelFile_WhenModelNotFound_Returns404()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.ModelNotFound));

        // Act
        var result = await Stream();

        // Assert
        var notFound = result.ShouldBeOfType<NotFoundObjectResult>();
        notFound.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        notFound.Value.ShouldBe("Model not found");
    }

    [Fact(DisplayName = "When the service returns Unauthorized, the controller returns 401.")]
    public async Task StreamModelFile_WhenUnauthorized_Returns401()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.Unauthorized));

        // Act
        var result = await Stream();

        // Assert
        var unauthorized = result.ShouldBeOfType<UnauthorizedObjectResult>();
        unauthorized.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        unauthorized.Value.ShouldBe("Sign in is required to download this file");
    }

    [Fact(DisplayName = "When the service returns Disabled, the controller returns 403 and the disabled message.")]
    public async Task StreamModelFile_WhenDisabled_Returns403()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.Disabled));

        // Act
        var result = await Stream();

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        status.Value.ShouldBe("Model downloads are disabled on this site");
    }

    [Fact(DisplayName = "When the service returns Forbidden, the controller returns ForbidResult.")]
    public async Task StreamModelFile_WhenForbidden_ReturnsForbid()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.Forbidden));

        // Act
        var result = await Stream();

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        status.Value.ShouldBe("You do not have permission to access this model");
    }

    [Fact(DisplayName = "When the service returns FileNotFound, the controller returns 404 with the unescaped name and available files.")]
    public async Task StreamModelFile_WhenFileNotFound_Returns404WithAvailableFiles()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.FileNotFound, available: "a.stl, b.stl"));

        // Act
        var result = await _controller.StreamModelFile(Guid.NewGuid().ToString(), "my%20file.stl", false, CancellationToken.None);

        // Assert
        var notFound = result.ShouldBeOfType<NotFoundObjectResult>();
        notFound.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        notFound.Value.ShouldBe("File 'my file.stl' not found. Available files: a.stl, b.stl");
    }

    [Fact(DisplayName = "When the service returns InvalidPath, the controller returns 500 and the path message.")]
    public async Task StreamModelFile_WhenInvalidPath_Returns500()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.InvalidPath));

        // Act
        var result = await Stream();

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        status.Value.ShouldBe("Invalid file path format");
    }

    [Fact(DisplayName = "When the service returns StorageMissing, the controller returns 404 and the storage message.")]
    public async Task StreamModelFile_WhenStorageMissing_Returns404()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.StorageMissing));

        // Act
        var result = await Stream();

        // Assert
        var notFound = result.ShouldBeOfType<NotFoundObjectResult>();
        notFound.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        notFound.Value.ShouldBe("File not found in storage");
    }

    [Fact(DisplayName = "When a download is counted, the controller writes the download count headers.")]
    public async Task StreamModelFile_WhenDownloadCounted_WritesCountHeaders()
    {
        // Arrange
        var stream = new MemoryStream([1, 2, 3]);
        Setup(Result(StreamModelFileStatus.Success, stream, "part.stl", "model/stl", downloads: 0, counted: true));

        // Act
        var result = await Stream();

        // Assert
        result.ShouldBeOfType<FileStreamResult>();
        _controller.Response.Headers[StreamModelFileDownloadCountHeaders.Downloads].ToString().ShouldBe("0");
        _controller.Response.Headers[StreamModelFileDownloadCountHeaders.Counted].ToString().ShouldBe("true");
        _controller.Response.Headers["Content-Disposition"].ToString().ShouldBe("attachment; filename=\"part.stl\"");
        _controller.Response.Headers["Cache-Control"].ToString().ShouldBe("public, max-age=3600");
    }

    [Fact(DisplayName = "When the download count is greater than zero, the controller writes the count headers.")]
    public async Task StreamModelFile_WhenDownloadsArePositive_WritesCountHeaders()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.Success, new MemoryStream([1]), "part.stl", "model/stl", downloads: 4, counted: false));

        // Act
        var result = await Stream();

        // Assert
        result.ShouldBeOfType<FileStreamResult>();
        _controller.Response.Headers[StreamModelFileDownloadCountHeaders.Downloads].ToString().ShouldBe("4");
        _controller.Response.Headers[StreamModelFileDownloadCountHeaders.Counted].ToString().ShouldBe("false");
    }

    [Fact(DisplayName = "When the count is zero and the download was not counted, the controller omits the count headers.")]
    public async Task StreamModelFile_WhenCountIsZeroAndNotCounted_OmitsCountHeaders()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.Success, new MemoryStream([1]), "part.stl", null, downloads: 0, counted: false));

        // Act
        var result = await Stream();

        // Assert
        var file = result.ShouldBeOfType<FileStreamResult>();
        file.ContentType.ShouldBe("application/octet-stream");
        _controller.Response.Headers.ContainsKey(StreamModelFileDownloadCountHeaders.Downloads).ShouldBeFalse();
        _controller.Response.Headers.ContainsKey(StreamModelFileDownloadCountHeaders.Counted).ShouldBeFalse();
    }

    [Fact(DisplayName = "When recordDownload is true, the controller passes true to the service.")]
    public async Task StreamModelFile_WhenRecordDownloadIsTrue_PassesFlagToService()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        Setup(Result(StreamModelFileStatus.Success, new MemoryStream([1]), "part.stl", "model/stl"));

        // Act
        await _controller.StreamModelFile(modelId.ToString(), "part.stl", true, CancellationToken.None);

        // Assert
        _service.Verify(service => service.StreamAsync(
            modelId,
            "part.stl",
            true,
            _controller.HttpContext,
            It.IsAny<ClaimsPrincipal>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the service returns success with a null stream, the controller returns 500.")]
    public async Task StreamModelFile_WhenSuccessContentIsNull_Returns500()
    {
        // Arrange
        Setup(Result(StreamModelFileStatus.Success, null, "part.stl", "model/stl"));

        // Act
        var result = await Stream();

        // Assert
        AssertServerError(result);
    }

    [Fact(DisplayName = "When the service throws, the controller returns 500.")]
    public async Task StreamModelFile_WhenServiceThrows_Returns500()
    {
        // Arrange
        _service
            .Setup(service => service.StreamAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<HttpContext>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        // Act
        var result = await Stream();

        // Assert
        AssertServerError(result);
    }

    private Task<IActionResult> Stream() =>
        _controller.StreamModelFile(Guid.NewGuid().ToString(), "part.stl", false, CancellationToken.None);

    private void Setup(StreamModelFileResult outcome)
    {
        _service
            .Setup(service => service.StreamAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<HttpContext>(),
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(outcome);
    }

    private static StreamModelFileResult Result(
        StreamModelFileStatus status,
        Stream? content = null,
        string? fileName = null,
        string? mimeType = null,
        int downloads = 0,
        bool counted = false,
        string? available = null) =>
        new(status, content, fileName, mimeType, downloads, counted, available);

    private static void AssertServerError(IActionResult result)
    {
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        status.Value.ShouldBe("An error occurred while streaming the file");
    }
}
