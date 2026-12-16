using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetActiveExtensibleThemeComponents;

[Collection("TestCollection")]
public class GetActiveExtensibleThemeComponentsIntegrationTests : SystemSettingsHostTest
{
    public GetActiveExtensibleThemeComponentsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetActiveExtensibleThemeComponents returns the expected status.")]
    public async Task GetActiveExtensibleThemeComponents_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.ActiveThemeId = "liquid-glass-default");
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("GET"), "/api/system-settings/extensible-theme/components");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET active extensible theme components still returns Ok.")]
    public async Task GetActiveExtensibleThemeComponents_PrivateSite_Returns200()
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
        var response = await client.GetAsync("/api/system-settings/extensible-theme/components");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AssertNoPrivateSiteMarker(response);
    }
}
