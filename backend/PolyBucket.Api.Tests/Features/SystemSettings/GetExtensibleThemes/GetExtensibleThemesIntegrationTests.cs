using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetExtensibleThemes;

[Collection("TestCollection")]
public class GetExtensibleThemesIntegrationTests : SystemSettingsHostTest
{
    public GetExtensibleThemesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetExtensibleThemes returns the expected status.")]
    public async Task GetExtensibleThemes_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("GET"), "/api/system-settings/extensible-theme/themes");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldContain("liquid-glass-default");
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET extensible themes still returns Ok.")]
    public async Task GetExtensibleThemes_PrivateSite_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/extensible-theme/themes");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AssertNoPrivateSiteMarker(response);
    }
}
