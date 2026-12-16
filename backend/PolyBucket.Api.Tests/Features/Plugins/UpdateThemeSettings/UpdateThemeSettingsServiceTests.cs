using Moq;
using PolyBucket.Api.Features.Plugins.ApplyTheme.Domain;
using PolyBucket.Api.Features.Plugins.Domain;
using PolyBucket.Api.Features.Plugins.UpdateThemeSettings.Domain;
using PolyBucket.Api.Features.Plugins.UpdateThemeSettings.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdateThemeSettings;

public class UpdateThemeSettingsServiceTests
{
    [Fact(DisplayName = "When the plugin id is blank, Update returns BadRequest.")]
    public async Task Update_BlankId_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IUpdateThemeSettingsRepository>();
        var service = new UpdateThemeSettingsService(repository.Object);

        // Act
        var result = await service.UpdateAsync(" ", new ThemeSettings());

        // Assert
        result.Status.ShouldBe(ThemeRequestStatus.BadRequest);
        repository.Verify(r => r.UpdateThemeSettingsAsync(It.IsAny<string>(), It.IsAny<ThemeSettings>()), Times.Never);
    }

    [Fact(DisplayName = "When settings are null, Update returns BadRequest.")]
    public async Task Update_NullSettings_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IUpdateThemeSettingsRepository>();
        var service = new UpdateThemeSettingsService(repository.Object);

        // Act
        var result = await service.UpdateAsync("sample", null!);

        // Assert
        result.Status.ShouldBe(ThemeRequestStatus.BadRequest);
        repository.Verify(r => r.UpdateThemeSettingsAsync(It.IsAny<string>(), It.IsAny<ThemeSettings>()), Times.Never);
    }

    [Fact(DisplayName = "When the theme is not active, Update returns BadRequest.")]
    public async Task Update_Inactive_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IUpdateThemeSettingsRepository>();
        repository.Setup(r => r.UpdateThemeSettingsAsync("missing", It.IsAny<ThemeSettings>()))
            .ReturnsAsync(new ThemeApplicationResult { Success = false, Message = "Theme from plugin missing is not currently active" });
        var service = new UpdateThemeSettingsService(repository.Object);

        // Act
        var result = await service.UpdateAsync("missing", new ThemeSettings());

        // Assert
        result.Status.ShouldBe(ThemeRequestStatus.BadRequest);
        result.Value!.Message.ShouldContain("not currently active");
    }
}
