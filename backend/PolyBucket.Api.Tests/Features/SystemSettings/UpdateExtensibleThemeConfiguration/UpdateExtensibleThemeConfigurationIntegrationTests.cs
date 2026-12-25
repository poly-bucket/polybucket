using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateExtensibleThemeConfiguration;

[Collection("TestCollection")]
public class UpdateExtensibleThemeConfigurationIntegrationTests : SystemSettingsHostTest
{
    public UpdateExtensibleThemeConfigurationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateExtensibleThemeConfiguration returns the expected status.")]
    public async Task UpdateExtensibleThemeConfiguration_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("PUT"), "/api/system-settings/extensible-theme/configuration");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, update extensible theme configuration returns Forbidden.")]
    public async Task UpdateExtensibleThemeConfiguration_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("theme-config-user@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/extensible-theme/configuration", Json("{}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings without the Admin role, update extensible theme configuration is authorized.")]
    public async Task UpdateExtensibleThemeConfiguration_PermissionOnly_IsAuthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("theme-config-perm@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/extensible-theme/configuration", Json("{}"));

        // Assert
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
    }
}
