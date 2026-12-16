using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.ValidateExtensibleThemeConfiguration;

[Collection("TestCollection")]
public class ValidateExtensibleThemeConfigurationIntegrationTests : SystemSettingsHostTest
{
    public ValidateExtensibleThemeConfigurationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, ValidateExtensibleThemeConfiguration returns the expected status.")]
    public async Task ValidateExtensibleThemeConfiguration_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("POST"), "/api/system-settings/extensible-theme/validate/default");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, validate extensible theme configuration returns Forbidden.")]
    public async Task ValidateExtensibleThemeConfiguration_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("theme-validate-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/system-settings/extensible-theme/validate/liquid-glass-default", Json("{}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When required colors are missing, validate extensible theme configuration returns an invalid result.")]
    public async Task ValidateExtensibleThemeConfiguration_MissingColors_ReturnsInvalid()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("theme-validate-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/system-settings/extensible-theme/validate/liquid-glass-default", Json("{}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("isValid").GetBoolean().ShouldBeFalse();
    }
}
