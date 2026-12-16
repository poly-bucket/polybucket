using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateFontAwesomeSettings;

[Collection("TestCollection")]
public class UpdateFontAwesomeSettingsIntegrationTests : SystemSettingsHostTest
{
    public UpdateFontAwesomeSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateFontAwesomeSettings returns the expected status.")]
    public async Task UpdateFontAwesomeSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("POST"), "/api/admin/fontawesome-settings");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, update Font Awesome settings returns Forbidden.")]
    public async Task UpdateFontAwesomeSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("fa-put-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/admin/fontawesome-settings", Json(Body(true)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings and is not an admin, update Font Awesome settings returns Forbidden.")]
    public async Task UpdateFontAwesomeSettings_PermissionOnly_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("fa-put-perm@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/admin/fontawesome-settings", Json(Body(true)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin saves the pro flag, GET pro-enabled returns that flag.")]
    public async Task UpdateFontAwesomeSettings_ProFlag_IsReturnedByGet()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("fa-put-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var enabled = await client.PostAsync("/api/admin/fontawesome-settings", Json(Body(true)));
        var on = await client.GetAsync("/api/admin/fontawesome-settings/pro-enabled");
        var disabled = await client.PostAsync("/api/admin/fontawesome-settings", Json(Body(false)));
        var off = await client.GetAsync("/api/admin/fontawesome-settings/pro-enabled");

        // Assert
        enabled.StatusCode.ShouldBe(HttpStatusCode.OK);
        disabled.StatusCode.ShouldBe(HttpStatusCode.OK);
        bool.Parse(await on.Content.ReadAsStringAsync()).ShouldBeTrue();
        bool.Parse(await off.Content.ReadAsStringAsync()).ShouldBeFalse();
    }

    private static string Body(bool enabled) =>
        $$"""{"isProEnabled":{{(enabled ? "true" : "false")}},"proLicenseKey":"","useProIcons":true,"fallbackToFree":true}""";
}
