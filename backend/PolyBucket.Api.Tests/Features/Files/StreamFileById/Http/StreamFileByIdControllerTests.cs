using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Files.StreamFileById.Domain;
using PolyBucket.Api.Features.Files.StreamFileById.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.StreamFileById.Http;

public class StreamFileByIdControllerTests
{
    private readonly Mock<IStreamFileByIdService> _service = new();
    private readonly StreamFileByIdController _controller;

    public StreamFileByIdControllerTests()
    {
        _controller = new StreamFileByIdController(_service.Object);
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

    [Fact(DisplayName = "When the service returns NotFound, the controller returns 404 and File not found.")]
    public async Task StreamFile_WhenNotFound_Returns404()
    {
        // Arrange
        Setup(new StreamFileByIdResult(StreamFileByIdStatus.NotFound, null, null, null));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        var notFound = result.ShouldBeOfType<NotFoundObjectResult>();
        notFound.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        notFound.Value.ShouldBe("File not found");
    }

    [Fact(DisplayName = "When the service returns Unauthorized, the controller returns 401.")]
    public async Task StreamFile_WhenUnauthorized_Returns401()
    {
        // Arrange
        Setup(new StreamFileByIdResult(StreamFileByIdStatus.Unauthorized, null, null, null));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        var unauthorized = result.ShouldBeOfType<UnauthorizedObjectResult>();
        unauthorized.StatusCode.ShouldBe(StatusCodes.Status401Unauthorized);
        unauthorized.Value.ShouldBe("Sign in is required to download this file");
    }

    [Fact(DisplayName = "When the service returns Disabled, the controller returns 403 and the disabled message.")]
    public async Task StreamFile_WhenDisabled_Returns403()
    {
        // Arrange
        Setup(new StreamFileByIdResult(StreamFileByIdStatus.Disabled, null, null, null));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        status.Value.ShouldBe("Model downloads are disabled on this site");
    }

    [Fact(DisplayName = "When the service returns Forbidden, the controller returns ForbidResult.")]
    public async Task StreamFile_WhenForbidden_ReturnsForbid()
    {
        // Arrange
        Setup(new StreamFileByIdResult(StreamFileByIdStatus.Forbidden, null, null, null));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        status.Value.ShouldBe("You do not have permission to access this file");
    }

    [Fact(DisplayName = "When the service returns StorageMissing, the controller returns 404 and the storage message.")]
    public async Task StreamFile_WhenStorageMissing_Returns404()
    {
        // Arrange
        Setup(new StreamFileByIdResult(StreamFileByIdStatus.StorageMissing, null, null, null));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        var notFound = result.ShouldBeOfType<NotFoundObjectResult>();
        notFound.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        notFound.Value.ShouldBe("File not found in storage");
    }

    [Fact(DisplayName = "When the service returns a stream, the controller returns the file and cache headers.")]
    public async Task StreamFile_WhenSuccess_ReturnsFileAndHeaders()
    {
        // Arrange
        var stream = new MemoryStream([1, 2, 3]);
        Setup(new StreamFileByIdResult(StreamFileByIdStatus.Success, stream, "widget.stl", "model/stl"));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        var file = result.ShouldBeOfType<FileStreamResult>();
        file.FileStream.ShouldBeSameAs(stream);
        file.ContentType.ShouldBe("model/stl");
        _controller.Response.Headers["Content-Disposition"].ToString().ShouldBe("attachment; filename=\"widget.stl\"");
        _controller.Response.Headers["Cache-Control"].ToString().ShouldBe("public, max-age=3600");
    }

    [Fact(DisplayName = "When the service returns success with a null MIME type, the controller uses application/octet-stream.")]
    public async Task StreamFile_WhenMimeTypeIsNull_UsesOctetStream()
    {
        // Arrange
        Setup(new StreamFileByIdResult(StreamFileByIdStatus.Success, new MemoryStream([1]), "widget.stl", null));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        var file = result.ShouldBeOfType<FileStreamResult>();
        file.ContentType.ShouldBe("application/octet-stream");
    }

    [Fact(DisplayName = "When the service returns success with a null stream, the controller returns 500.")]
    public async Task StreamFile_WhenSuccessContentIsNull_Returns500()
    {
        // Arrange
        Setup(new StreamFileByIdResult(StreamFileByIdStatus.Success, null, "widget.stl", "model/stl"));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        AssertServerError(result);
    }

    [Fact(DisplayName = "When the service returns Error, the controller returns 500.")]
    public async Task StreamFile_WhenError_Returns500()
    {
        // Arrange
        Setup(new StreamFileByIdResult(StreamFileByIdStatus.Error, null, null, null));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        AssertServerError(result);
    }

    [Fact(DisplayName = "When the service throws, the controller returns 500.")]
    public async Task StreamFile_WhenServiceThrows_Returns500()
    {
        // Arrange
        _service
            .Setup(service => service.StreamAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        // Act
        var result = await _controller.StreamFile(Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        AssertServerError(result);
    }

    private void Setup(StreamFileByIdResult outcome)
    {
        _service
            .Setup(service => service.StreamAsync(It.IsAny<Guid>(), It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(outcome);
    }

    private static void AssertServerError(IActionResult result)
    {
        var status = result.ShouldBeOfType<ObjectResult>();
        status.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        status.Value.ShouldBe("An error occurred while streaming the file");
    }
}
