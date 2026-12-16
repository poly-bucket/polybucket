using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.RemoveTheme.Domain;
using PolyBucket.Api.Features.Plugins.RemoveTheme.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.RemoveTheme;

public class RemoveThemeControllerTests
{
    [Fact(DisplayName = "When the theme is not active, RemoveTheme returns BadRequest.")]
    public async Task RemoveTheme_Inactive_ReturnsBadRequest()
    {
        // Arrange
        var value = new ThemeApplicationResult { Success = false, Message = "Theme from plugin missing is not currently active" };
        var service = new Mock<IRemoveThemeService>();
        service.Setup(s => s.RemoveAsync("missing")).ReturnsAsync(new ThemeSimpleOutcome<ThemeApplicationResult> { Status = ThemeRequestStatus.BadRequest, Value = value });
        var controller = new RemoveThemeController(service.Object);

        // Act
        var result = await controller.RemoveTheme("missing");

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBe(value);
    }

    [Fact(DisplayName = "When the theme is removed, RemoveTheme returns Ok.")]
    public async Task RemoveTheme_Active_ReturnsOk()
    {
        // Arrange
        var value = new ThemeApplicationResult { Success = true };
        var service = new Mock<IRemoveThemeService>();
        service.Setup(s => s.RemoveAsync("sample")).ReturnsAsync(new ThemeSimpleOutcome<ThemeApplicationResult> { Status = ThemeRequestStatus.Ok, Value = value });
        var controller = new RemoveThemeController(service.Object);

        // Act
        var result = await controller.RemoveTheme("sample");

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(value);
    }
}
