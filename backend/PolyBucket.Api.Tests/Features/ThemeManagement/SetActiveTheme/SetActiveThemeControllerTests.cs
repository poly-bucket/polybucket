using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ThemeManagement.SetActiveTheme.Domain;
using PolyBucket.Api.Features.ThemeManagement.SetActiveTheme.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.ThemeManagement.SetActiveTheme;

public class SetActiveThemeControllerTests
{
    private readonly Mock<ISetActiveThemeService> _service = new();
    private readonly SetActiveThemeController _controller;

    public SetActiveThemeControllerTests()
    {
        _controller = new SetActiveThemeController(_service.Object);
    }

    [Fact(DisplayName = "When activation succeeds, SetActiveTheme returns Ok and passes the theme id.")]
    public async Task SetActiveTheme_Success_ReturnsOk()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        var response = new SetActiveThemeResponse { Success = true, Message = "Theme activated successfully." };
        _service.Setup(service => service.SetActiveThemeAsync(15, token)).ReturnsAsync(response);

        // Act
        var result = await _controller.SetActiveTheme("15", token);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(response);
        _service.Verify(service => service.SetActiveThemeAsync(15, token), Times.Once);
    }

    [Fact(DisplayName = "When activation fails, SetActiveTheme returns Bad Request with the service body.")]
    public async Task SetActiveTheme_Failure_ReturnsBadRequest()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        var token = source.Token;
        var response = new SetActiveThemeResponse { Success = false, Message = "Theme not found." };
        _service.Setup(service => service.SetActiveThemeAsync(15, token)).ReturnsAsync(response);

        // Act
        var result = await _controller.SetActiveTheme("15", token);

        // Assert
        var badRequest = result.Result.ShouldBeOfType<BadRequestObjectResult>();
        badRequest.Value.ShouldBe(response);
    }
}
