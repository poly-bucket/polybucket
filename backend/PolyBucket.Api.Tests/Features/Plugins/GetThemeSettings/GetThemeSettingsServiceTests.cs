using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.GetThemeSettings.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.GetThemeSettings;

public class GetThemeSettingsServiceTests
{
    [Fact(DisplayName = "When the plugin id is blank, GetSettings returns BadRequest.")]
    public void GetSettings_BlankId_ReturnsBadRequest()
    {
        // Arrange
        var service = new GetThemeSettingsService();

        // Act
        var result = service.GetSettings(" ");

        // Assert
        result.Status.ShouldBe(ThemeRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When the plugin is not installed, GetSettings returns the built-in colors.")]
    public void GetSettings_UnknownId_ReturnsOk()
    {
        // Arrange
        var service = new GetThemeSettingsService();

        // Act
        var result = service.GetSettings("not-installed");

        // Assert
        result.Status.ShouldBe(ThemeRequestStatus.Ok);
        result.Value.ShouldNotBeNull();
        result.Value.PrimaryColor.ShouldBe("#007bff");
        result.Value.BackgroundColor.ShouldBe("#ffffff");
    }
}
