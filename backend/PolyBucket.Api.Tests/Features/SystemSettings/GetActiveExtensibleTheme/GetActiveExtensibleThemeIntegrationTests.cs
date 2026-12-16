using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetActiveExtensibleTheme;

[Collection("TestCollection")]
public class GetActiveExtensibleThemeIntegrationTests : SystemSettingsHostTest
{
    public GetActiveExtensibleThemeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetActiveExtensibleTheme returns the expected status.")]
    public async Task GetActiveExtensibleTheme_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.ActiveThemeId = "liquid-glass-default");
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("GET"), "/api/system-settings/extensible-theme/active");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("id").GetString().ShouldBe("liquid-glass-default");
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET active extensible theme still returns Ok.")]
    public async Task GetActiveExtensibleTheme_PrivateSite_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        await SeedSetupAsync(setup =>
        {
            setup.AllowPublicBrowsing = false;
            setup.ActiveThemeId = "liquid-glass-default";
        });
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/extensible-theme/active");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AssertNoPrivateSiteMarker(response);
    }
}
