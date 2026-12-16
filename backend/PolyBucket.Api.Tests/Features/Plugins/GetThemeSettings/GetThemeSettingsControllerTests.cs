using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.GetThemeSettings.Domain;
using PolyBucket.Api.Features.Plugins.GetThemeSettings.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetThemeSettings;

public class GetThemeSettingsControllerTests
{
    [Fact(DisplayName = "When the plugin id is blank, GetThemeSettings returns BadRequest.")]
    public void GetThemeSettings_BlankId_ReturnsBadRequest()
    {
        // Arrange
        var service = new Mock<IGetThemeSettingsService>();
        service.Setup(s => s.GetSettings(" ")).Returns(new ThemeSimpleOutcome<ThemeSettings> { Status = ThemeRequestStatus.BadRequest });
        var controller = new GetThemeSettingsController(service.Object);

        // Act
        var result = controller.GetThemeSettings(" ");

        // Assert
        result.Result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When a theme id is present, GetThemeSettings returns Ok.")]
    public void GetThemeSettings_AnyId_ReturnsOk()
    {
        // Arrange
        var value = new ThemeSettings { PrimaryColor = "#007bff" };
        var service = new Mock<IGetThemeSettingsService>();
        service.Setup(s => s.GetSettings("missing")).Returns(new ThemeSimpleOutcome<ThemeSettings> { Status = ThemeRequestStatus.Ok, Value = value });
        var controller = new GetThemeSettingsController(service.Object);

        // Act
        var result = controller.GetThemeSettings("missing");

        // Assert
        result.Result.ShouldBeOfType<OkObjectResult>().Value.ShouldBe(value);
    }
}
