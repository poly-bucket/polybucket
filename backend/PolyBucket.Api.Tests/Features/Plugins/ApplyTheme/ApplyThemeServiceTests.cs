using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.ApplyTheme;

public class ApplyThemeServiceTests
{
    [Fact(DisplayName = "When the plugin id is blank, Apply returns BadRequest.")]
    public void Apply_BlankId_ReturnsBadRequest()
    {
        // Arrange
        var service = new ApplyThemeService();

        // Act
        var result = service.Apply(" ");

        // Assert
        result.Status.ShouldBe(ThemeRequestStatus.BadRequest);
    }

    [Fact(DisplayName = "When the plugin is not installed, Apply still returns the built-in colors.")]
    public void Apply_UnknownId_ReturnsOk()
    {
        // Arrange
        var service = new ApplyThemeService();

        // Act
        var result = service.Apply("not-installed");

        // Assert
        result.Status.ShouldBe(ThemeRequestStatus.Ok);
        result.Value.ShouldNotBeNull();
        result.Value.Success.ShouldBeTrue();
        result.Value.AppliedVariables["--primary-color"].ShouldBe("#007bff");
    }
}
