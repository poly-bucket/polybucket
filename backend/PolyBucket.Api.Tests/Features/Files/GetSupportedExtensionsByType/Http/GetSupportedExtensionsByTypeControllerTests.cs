using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Files.GetSupportedExtensionsByType.Domain;
using PolyBucket.Api.Features.Files.GetSupportedExtensionsByType.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetSupportedExtensionsByType.Http;

public class GetSupportedExtensionsByTypeControllerTests
{
    private readonly Mock<IGetSupportedExtensionsByTypeService> _service = new();
    private readonly GetSupportedExtensionsByTypeController _controller;

    public GetSupportedExtensionsByTypeControllerTests()
    {
        _controller = new GetSupportedExtensionsByTypeController(_service.Object);
    }

    [Fact(DisplayName = "When the controller is constructed, it is not null.")]
    public void Controller_IsCreated()
    {
        _controller.ShouldNotBeNull();
    }

    [Theory(DisplayName = "When the file type is blank, the controller returns 400 and does not call the service.")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public async Task GetSupportedExtensionsForType_WhenFileTypeIsBlank_ReturnsBadRequest(string? fileType)
    {
        // Arrange
        // Act
        var action = await _controller.GetSupportedExtensionsForType(fileType!, CancellationToken.None);

        // Assert
        var badRequest = action.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        Read(badRequest.Value, "message").ShouldBe("File type parameter is required");
        _service.Verify(
            service => service.GetSupportedExtensionsForTypeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When the service returns extensions for a type, the controller returns 200 and that list.")]
    public async Task GetSupportedExtensionsForType_WhenServiceSucceeds_ReturnsOk()
    {
        // Arrange
        var expected = new List<string> { ".png", ".jpg" };
        _service
            .Setup(service => service.GetSupportedExtensionsForTypeAsync("Image", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        // Act
        var action = await _controller.GetSupportedExtensionsForType("Image", CancellationToken.None);

        // Assert
        var ok = action.Result.ShouldBeOfType<OkObjectResult>();
        ok.StatusCode.ShouldBe(StatusCodes.Status200OK);
        ok.Value.ShouldBe(expected);
    }

    [Fact(DisplayName = "When the service throws, the controller returns 500 and the type error message.")]
    public async Task GetSupportedExtensionsForType_WhenServiceThrows_Returns500()
    {
        // Arrange
        _service
            .Setup(service => service.GetSupportedExtensionsForTypeAsync("Image", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db down"));

        // Act
        var action = await _controller.GetSupportedExtensionsForType("Image", CancellationToken.None);

        // Assert
        var error = action.Result.ShouldBeOfType<ObjectResult>();
        error.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        Read(error.Value, "message").ShouldBe("Error retrieving supported extensions for type");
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
