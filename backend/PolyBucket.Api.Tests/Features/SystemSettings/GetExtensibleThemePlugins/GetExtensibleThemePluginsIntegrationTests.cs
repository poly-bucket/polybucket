using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetExtensibleThemePlugins;

[Collection("TestCollection")]
public class GetExtensibleThemePluginsIntegrationTests : SystemSettingsHostTest
{
    public GetExtensibleThemePluginsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetExtensibleThemePlugins returns the expected status.")]
    public async Task GetExtensibleThemePlugins_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("GET"), "/api/system-settings/extensible-theme/plugins");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, GET extensible theme plugins returns Forbidden.")]
    public async Task GetExtensibleThemePlugins_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("theme-plugins-user@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/extensible-theme/plugins");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings and is not an admin, GET extensible theme plugins returns Forbidden.")]
    public async Task GetExtensibleThemePlugins_PermissionOnly_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("theme-plugins-perm@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/extensible-theme/plugins");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller is an admin, GET extensible theme plugins returns Ok.")]
    public async Task GetExtensibleThemePlugins_Admin_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("theme-plugins-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/system-settings/extensible-theme/plugins");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
