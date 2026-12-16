using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ThemeManagement.GetThemes.Domain;
using PolyBucket.Api.Features.ThemeManagement.GetThemes.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.GetThemes;

public class GetThemesControllerTests
{
    private readonly Mock<IGetThemesService> _service = new();
    private readonly GetThemesController _controller;

    public GetThemesControllerTests()
    {
        _controller = new GetThemesController(_service.Object);
    }

    [Fact(DisplayName = "When themes are loaded, GetThemes returns Ok with the service body.")]
    public async Task GetThemes_ReturnsOk()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        var payload = new ThemeListResponse
        {
            Themes =
            [
                new ThemeDto { Id = 1, Name = "Alpha" },
                new ThemeDto { Id = 2, Name = "Zed" }
            ],
            ActiveTheme = new ThemeDto { Id = 1, Name = "Alpha", IsActive = true }
        };
        _service.Setup(service => service.GetThemesAsync(token)).ReturnsAsync(payload);

        // Act
        var result = await _controller.GetThemes(token);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(payload);
        _service.Verify(service => service.GetThemesAsync(token), Times.Once);
    }
}
