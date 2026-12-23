using Microsoft.Extensions.Options;
using PolyBucket.Api.Settings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Settings;

public class McpSettingsValidatorTests
{
    private readonly McpSettingsValidator _validator = new();

    [Fact(DisplayName = "Validate succeeds for normalized host and CORS entries.")]
    public void Validate_ValidSettings_Succeeds()
    {
        // Arrange
        var settings = new McpSettings
        {
            AllowedHosts = ["https://models.example.com", "api.local:8080"],
            CorsAllowedOrigins = ["https://client.example.com"]
        };

        // Act
        var result = _validator.Validate(Options.DefaultName, settings);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate fails when allowed hosts include a wildcard.")]
    public void Validate_WildcardHost_Fails()
    {
        // Arrange
        var settings = new McpSettings { AllowedHosts = ["*"] };

        // Act
        var result = _validator.Validate(Options.DefaultName, settings);

        // Assert
        result.Failed.ShouldBeTrue();
        result.Failures.ShouldNotBeEmpty();
    }
}