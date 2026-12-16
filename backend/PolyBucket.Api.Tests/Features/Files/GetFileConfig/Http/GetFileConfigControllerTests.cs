using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Files.GetFileConfig.Domain;
using PolyBucket.Api.Features.Files.GetFileConfig.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetFileConfig.Http;

public class GetFileConfigControllerTests
{
    private readonly Mock<IGetFileConfigService> _service = new();
    private readonly GetFileConfigController _controller;

    public GetFileConfigControllerTests()
    {
        _controller = new GetFileConfigController(_service.Object);
    }

    [Fact(DisplayName = "When the controller is constructed, it is not null.")]
    public void Controller_IsCreated()
    {
        _controller.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the service returns file config, the controller returns 200 and that body.")]
    public async Task GetFileConfig_WhenServiceSucceeds_ReturnsOk()
    {
        // Arrange
        var expected = new FileConfigResponse
        {
            StorageProvider = "silo",
            MaxTotalFileSize = 25,
            MaxFilesPerUpload = 3,
            SupportedExtensions = [".stl"]
        };
        _service
            .Setup(service => service.GetFileConfigAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        // Act
        var action = await _controller.GetFileConfig(CancellationToken.None);

        // Assert
        var ok = action.Result.ShouldBeOfType<OkObjectResult>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldBeSameAs(expected);
    }

    [Fact(DisplayName = "When the service throws, the controller returns 500 and the file config error message.")]
    public async Task GetFileConfig_WhenServiceThrows_Returns500()
    {
        // Arrange
        _service
            .Setup(service => service.GetFileConfigAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db down"));

        // Act
        var action = await _controller.GetFileConfig(CancellationToken.None);

        // Assert
        var error = action.Result.ShouldBeOfType<ObjectResult>();
        error.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        Message(error.Value).ShouldBe("Error retrieving file configuration");
        ErrorText(error.Value).ShouldBe("db down");
    }

    private static string Message(object? value) => Read(value, "message");

    private static string ErrorText(object? value) => Read(value, "error");

    private static string Read(object? value, string propertyName)
    {
        value.ShouldNotBeNull();
        var property = value!.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        property.ShouldNotBeNull();
        return property!.GetValue(value) as string ?? string.Empty;
    }
}
