using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetFontAwesomeSettings;

[Collection("TestCollection")]
public class GetFontAwesomeSettingsIntegrationTests : SystemSettingsHostTest
{
    public GetFontAwesomeSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetFontAwesomeSettings returns the expected status.")]
    public async Task GetFontAwesomeSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/fontawesome-settings");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, GET Font Awesome settings returns Unauthorized.")]
    public async Task GetFontAwesomeSettings_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.GetAsync("/api/admin/fontawesome-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, GET Font Awesome settings returns Forbidden.")]
    public async Task GetFontAwesomeSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("fa-get-user@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/admin/fontawesome-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings, GET Font Awesome settings returns the saved key state.")]
    public async Task GetFontAwesomeSettings_Permission_ReturnsSavedState()
    {
        // Arrange
        await ResetStateAsync();
        DbContext.FontAwesomeSettings.Add(new FontAwesomeSettings
        {
            Id = Guid.NewGuid(),
            IsProEnabled = true,
            ProLicenseKey = new string('a', 32),
            UseProIcons = true,
            FallbackToFree = true
        });
        await DbContext.SaveChangesAsync();
        using var client = await PermissionClientAsync("fa-get-perm@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/admin/fontawesome-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("isProEnabled").GetBoolean().ShouldBeTrue();
        body.GetProperty("hasProLicenseKey").GetBoolean().ShouldBeTrue();
    }

    [Fact(DisplayName = "When the Admin role grant is removed, GET Font Awesome settings still returns Ok.")]
    public async Task GetFontAwesomeSettings_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("fa-get-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/admin/fontawesome-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET Font Awesome settings returns Unauthorized with the site access marker.")]
    public async Task GetFontAwesomeSettings_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/admin/fontawesome-settings");

        // Assert
        AssertPrivateSiteDenied(response);
    }
}
