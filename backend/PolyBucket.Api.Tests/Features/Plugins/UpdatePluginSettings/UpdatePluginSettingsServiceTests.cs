using Moq;
using PolyBucket.Api.Common.Plugins;
using PolyBucket.Api.Features.Plugins.UpdatePluginSettings.Domain;
using PolyBucket.Api.Features.Plugins.UpdatePluginSettings.Http;
using PolyBucket.Api.Features.Plugins.UpdatePluginSettings.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Plugins.UpdatePluginSettings;

public class UpdatePluginSettingsServiceTests
{
    [Fact(DisplayName = "When the plugin is missing, UpdateSettings returns null.")]
    public void UpdateSettings_Missing_ReturnsNull()
    {
        // Arrange
        var repository = new Mock<IUpdatePluginSettingsRepository>();
        repository.Setup(r => r.FindPlugin("missing")).Returns((IPlugin?)null);
        var service = new UpdatePluginSettingsService(repository.Object);

        // Act
        var result = service.UpdateSettings("missing", Request(new Dictionary<string, object>()));

        // Assert
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "When a setting key is unknown, UpdateSettings returns a validation error.")]
    public void UpdateSettings_UnknownKey_ReturnsError()
    {
        // Arrange
        var service = Service();

        // Act
        var result = service.UpdateSettings("sample", Request(new Dictionary<string, object> { ["nope"] = "x" }));

        // Assert
        result.ShouldNotBeNull();
        result.Success.ShouldBeFalse();
        result.ValidationErrors.ShouldContain("Unknown setting: nope");
    }

    [Fact(DisplayName = "When a required setting is missing, UpdateSettings returns a validation error.")]
    public void UpdateSettings_MissingRequired_ReturnsError()
    {
        // Arrange
        var service = Service();

        // Act
        var result = service.UpdateSettings("sample", Request(new Dictionary<string, object>()));

        // Assert
        result.ShouldNotBeNull();
        result.Success.ShouldBeFalse();
        result.ValidationErrors.ShouldContain("Required setting 'apiKey' is missing");
    }

    [Fact(DisplayName = "When a required setting is empty, UpdateSettings returns a validation error.")]
    public void UpdateSettings_EmptyRequired_ReturnsError()
    {
        // Arrange
        var service = Service();

        // Act
        var result = service.UpdateSettings("sample", Request(new Dictionary<string, object> { ["apiKey"] = "" }));

        // Assert
        result.ShouldNotBeNull();
        result.Success.ShouldBeFalse();
        result.ValidationErrors.ShouldContain("Required setting 'apiKey' is missing or empty");
    }

    [Fact(DisplayName = "When required settings are present, UpdateSettings returns success.")]
    public void UpdateSettings_Valid_ReturnsSuccess()
    {
        // Arrange
        var service = Service();

        // Act
        var result = service.UpdateSettings("sample", Request(new Dictionary<string, object> { ["apiKey"] = "secret" }));

        // Assert
        result.ShouldNotBeNull();
        result.Success.ShouldBeTrue();
        result.UpdatedSettings["apiKey"].ShouldBe("secret");
    }

    private static UpdatePluginSettingsService Service()
    {
        var plugin = new Mock<IPlugin>();
        plugin.Setup(p => p.Metadata).Returns(new PluginMetadata
        {
            Settings = new Dictionary<string, PluginSetting>
            {
                ["apiKey"] = new PluginSetting { Name = "apiKey", Required = true }
            }
        });
        var repository = new Mock<IUpdatePluginSettingsRepository>();
        repository.Setup(r => r.FindPlugin("sample")).Returns(plugin.Object);
        return new UpdatePluginSettingsService(repository.Object);
    }

    private static UpdatePluginSettingsRequest Request(Dictionary<string, object> settings) =>
        new() { Settings = settings };
}
