using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetSiteSettings;

[Collection("TestCollection")]
public class GetSiteSettingsIntegrationTests : SystemSettingsHostTest
{
    public GetSiteSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetSiteSettings returns the expected status.")]
    public async Task GetSiteSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("GET"), "/api/SystemSetup/site-settings");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, GET site settings returns Forbidden.")]
    public async Task GetSiteSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("site-settings-user@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/SystemSetup/site-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When no setup row exists, GET site settings returns the default site name.")]
    public async Task GetSiteSettings_NoRow_ReturnsDefaults()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("site-settings-empty@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/SystemSetup/site-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("settings").GetProperty("siteName").GetString().ShouldBe("PolyBucket");
    }

    [Fact(DisplayName = "When a setup row exists, GET site settings returns the saved site name.")]
    public async Task GetSiteSettings_SavedRow_ReturnsName()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.SiteName = "Saved Site");
        var session = await AdminSessionAsync("site-settings-saved@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/SystemSetup/site-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("settings").GetProperty("siteName").GetString().ShouldBe("Saved Site");
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET site settings returns Unauthorized with the site access marker.")]
    public async Task GetSiteSettings_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/SystemSetup/site-settings");

        // Assert
        AssertPrivateSiteDenied(response);
    }
}
