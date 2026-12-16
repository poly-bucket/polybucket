using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetSiteModelSettings;

[Collection("TestCollection")]
public class GetSiteModelSettingsIntegrationTests : SystemSettingsHostTest
{
    public GetSiteModelSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetSiteModelSettings returns the expected status.")]
    public async Task GetSiteModelSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/system-settings/model-settings");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When a setup row exists, an anonymous GET site model settings returns Ok.")]
    public async Task GetSiteModelSettings_SavedRow_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.DefaultModelPrivacy = PrivacySettings.Private);
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/model-settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("settings").GetProperty("defaultModelPrivacy").GetString().ShouldBe("Private");
    }
}
