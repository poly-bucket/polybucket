using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Files.GetSupportedExtensions.Domain;
using PolyBucket.Api.Features.Files.GetSupportedExtensions.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetSupportedExtensions.Http;

public class GetSupportedExtensionsControllerTests
{
    private readonly Mock<IGetSupportedExtensionsService> _service = new();
    private readonly GetSupportedExtensionsController _controller;

    public GetSupportedExtensionsControllerTests()
    {
        _controller = new GetSupportedExtensionsController(_service.Object);
    }

    [Fact(DisplayName = "When the controller is constructed, it is not null.")]
    public void Controller_IsCreated()
    {
        _controller.ShouldNotBeNull();
    }

    [Fact(DisplayName = "When the service returns extensions, the controller returns 200 and that list.")]
    public async Task GetSupportedExtensions_WhenServiceSucceeds_ReturnsOk()
    {
        // Arrange
        var expected = new List<string> { ".obj", ".stl" };
        _service
            .Setup(service => service.GetSupportedExtensionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        // Act
        var action = await _controller.GetSupportedExtensions(CancellationToken.None);

        // Assert
        var ok = action.Result.ShouldBeOfType<OkObjectResult>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldBe(expected);
    }

    [Fact(DisplayName = "When the service throws, the controller returns 500 and the extensions error message.")]
    public async Task GetSupportedExtensions_WhenServiceThrows_Returns500()
    {
        // Arrange
        _service
            .Setup(service => service.GetSupportedExtensionsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db down"));

        // Act
        var action = await _controller.GetSupportedExtensions(CancellationToken.None);

        // Assert
        var error = action.Result.ShouldBeOfType<ObjectResult>();
        error.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        Read(error.Value, "message").ShouldBe("Error retrieving supported extensions");
        Read(error.Value, "error").ShouldBe("db down");
    }

    private static string Read(object? value, string propertyName)
    {
        value.ShouldNotBeNull();
        var property = value!.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        property.ShouldNotBeNull();
        return property!.GetValue(value) as string ?? string.Empty;
    }
}
