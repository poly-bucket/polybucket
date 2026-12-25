using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateThemeSettings;

[Collection("TestCollection")]
public class UpdateThemeSettingsIntegrationTests : SystemSettingsHostTest
{
    private const string ThemeBody = """
        {"primaryColor":"#112233","primaryLightColor":"#818cf8","primaryDarkColor":"#4f46e5","secondaryColor":"#8b5cf6","secondaryLightColor":"#a78bfa","secondaryDarkColor":"#7c3aed","accentColor":"#06b6d4","accentLightColor":"#22d3ee","accentDarkColor":"#0891b2","backgroundPrimaryColor":"#0f0f23","backgroundSecondaryColor":"#1a1a2e","backgroundTertiaryColor":"#16213e"}
        """;

    public UpdateThemeSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateThemeSettings returns the expected status.")]
    public async Task UpdateThemeSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/system-settings/theme")
        {
            Content = Json(ThemeBody)
        };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, update theme settings returns Forbidden.")]
    public async Task UpdateThemeSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("theme-put-user@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/theme", Json(ThemeBody));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings without the Admin role, update theme settings is authorized.")]
    public async Task UpdateThemeSettings_PermissionOnly_IsAuthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("theme-put-perm@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/theme", Json(ThemeBody));

        // Assert
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When no setup row exists, update theme settings returns BadRequest.")]
    public async Task UpdateThemeSettings_NoRow_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("theme-put-missing@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PutAsync("/api/system-settings/theme", Json(ThemeBody));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When theme colors are valid, the public GET returns the saved primary color.")]
    public async Task UpdateThemeSettings_Valid_IsReturnedByGet()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync();
        var session = await AdminSessionAsync("theme-put-ok@polybucket.test");
        using var client = session.Client;
        using var anonymous = AnonymousClient();

        // Act
        var update = await client.PutAsync("/api/system-settings/theme", Json(ThemeBody));
        var read = await anonymous.GetAsync("/api/system-settings/theme");

        // Assert
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(read)).GetProperty("themeSettings").GetProperty("primaryColor").GetString().ShouldBe("#112233");
    }
}
