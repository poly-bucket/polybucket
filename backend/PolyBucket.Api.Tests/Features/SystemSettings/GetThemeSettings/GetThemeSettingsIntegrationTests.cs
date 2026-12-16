using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetThemeSettings;

[Collection("TestCollection")]
public class GetThemeSettingsIntegrationTests : SystemSettingsHostTest
{
    public GetThemeSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When no setup row exists, GET theme settings returns BadRequest.")]
    public async Task GetThemeSettings_NoRow_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/theme");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When a setup row exists, an anonymous GET theme settings returns Ok.")]
    public async Task GetThemeSettings_Anonymous_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.PrimaryColor = "#112233");
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/theme");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("themeSettings").GetProperty("primaryColor").GetString().ShouldBe("#112233");
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET theme settings still returns Ok.")]
    public async Task GetThemeSettings_PrivateSite_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/theme");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AssertNoPrivateSiteMarker(response);
    }
}
