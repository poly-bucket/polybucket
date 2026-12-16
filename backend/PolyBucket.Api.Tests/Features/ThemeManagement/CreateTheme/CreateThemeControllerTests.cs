using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ThemeManagement.CreateTheme.Domain;
using PolyBucket.Api.Features.ThemeManagement.CreateTheme.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.CreateTheme;

public class CreateThemeControllerTests
{
    private readonly Mock<ICreateThemeService> _service = new();
    private readonly CreateThemeController _controller;

    public CreateThemeControllerTests()
    {
        _controller = new CreateThemeController(_service.Object);
    }

    [Fact(DisplayName = "When model state is invalid, CreateTheme returns Bad Request and does not call the service.")]
    public async Task CreateTheme_InvalidModelState_ReturnsBadRequest()
    {
        // Arrange
        _controller.ModelState.AddModelError("Name", "required");

        // Act
        var result = await _controller.CreateTheme(SampleRequest("Ocean"), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
        _service.Verify(
            service => service.CreateThemeAsync(It.IsAny<CreateThemeRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "When theme creation succeeds, CreateTheme returns Ok with the service body.")]
    public async Task CreateTheme_Success_ReturnsOk()
    {
        // Arrange
        var response = new CreateThemeResponse { Success = true, Message = "Theme created successfully." };
        _service.Setup(service => service.CreateThemeAsync(It.IsAny<CreateThemeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.CreateTheme(SampleRequest("Ocean"), CancellationToken.None);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(response);
    }

    [Fact(DisplayName = "When theme creation fails, CreateTheme returns Bad Request with the service body.")]
    public async Task CreateTheme_Failure_ReturnsBadRequest()
    {
        // Arrange
        var response = new CreateThemeResponse { Success = false, Message = "A theme with this name already exists." };
        _service.Setup(service => service.CreateThemeAsync(It.IsAny<CreateThemeRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _controller.CreateTheme(SampleRequest("Ocean"), CancellationToken.None);

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe(response);
    }

    private static CreateThemeRequest SampleRequest(string name) => new()
    {
        Name = name,
        Description = "Shore",
        IsDefault = false,
        Colors = new ThemeColorsDto
        {
            Primary = "#111111",
            PrimaryLight = "#222222",
            PrimaryDark = "#333333",
            Secondary = "#444444",
            SecondaryLight = "#555555",
            SecondaryDark = "#666666",
            Accent = "#777777",
            AccentLight = "#888888",
            AccentDark = "#999999",
            BackgroundPrimary = "#aaaaaa",
            BackgroundSecondary = "#bbbbbb",
            BackgroundTertiary = "#cccccc"
        }
    };
}
