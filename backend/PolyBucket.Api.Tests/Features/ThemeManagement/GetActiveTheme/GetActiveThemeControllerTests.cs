using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ThemeManagement.GetActiveTheme.Domain;
using PolyBucket.Api.Features.ThemeManagement.GetActiveTheme.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.GetActiveTheme;

public class GetActiveThemeControllerTests
{
    private readonly Mock<IGetActiveThemeService> _service = new();
    private readonly GetActiveThemeController _controller;

    public GetActiveThemeControllerTests()
    {
        _controller = new GetActiveThemeController(_service.Object);
    }

    [Fact(DisplayName = "When no theme is active, GetActiveTheme returns Not Found.")]
    public async Task GetActiveTheme_None_ReturnsNotFound()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        _service.Setup(service => service.GetActiveThemeAsync(token)).ReturnsAsync((ThemeDto?)null);

        // Act
        var result = await _controller.GetActiveTheme(token);

        // Assert
        var notFound = result.Result.ShouldBeOfType<NotFoundObjectResult>();
        notFound.Value.ShouldBe("No active theme found");
        _service.Verify(service => service.GetActiveThemeAsync(token), Times.Once);
    }

    [Fact(DisplayName = "When a theme is active, GetActiveTheme returns Ok with that theme.")]
    public async Task GetActiveTheme_Found_ReturnsOk()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        var theme = new ThemeDto
        {
            Id = 4,
            Name = "Ocean",
            IsActive = true,
            Colors = new ThemeColorsDto { Primary = "#111111" }
        };
        _service.Setup(service => service.GetActiveThemeAsync(token)).ReturnsAsync(theme);

        // Act
        var result = await _controller.GetActiveTheme(token);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(theme);
    }
}
