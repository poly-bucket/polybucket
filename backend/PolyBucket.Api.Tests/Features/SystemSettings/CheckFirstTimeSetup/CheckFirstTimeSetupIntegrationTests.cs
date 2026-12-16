using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.CheckFirstTimeSetup;

[Collection("TestCollection")]
public class CheckFirstTimeSetupIntegrationTests : SystemSettingsHostTest
{
    public CheckFirstTimeSetupIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, CheckFirstTimeSetup returns the expected status.")]
    public async Task CheckFirstTimeSetup_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("GET"), "/api/SystemSetup/status");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(response);
        body.GetProperty("isFirstTimeSetup").GetBoolean().ShouldBeTrue();
        body.GetProperty("currentStep").GetString().ShouldBe("admin");
        body.GetProperty("completedSteps").GetInt32().ShouldBe(0);
    }

    [Fact(DisplayName = "When each setup flag changes, GET setup status reports the next step.")]
    public async Task CheckFirstTimeSetup_Flags_ChangeCurrentStep()
    {
        // Arrange
        await ResetStateAsync();
        using var client = AnonymousClient();
        await SeedSetupAsync(setup =>
        {
            setup.IsAdminConfigured = true;
            setup.IsSiteConfigured = false;
            setup.IsStorageConfigured = false;
            setup.IsEmailConfigured = false;
        });

        // Act
        var adminOnly = await client.GetAsync("/api/SystemSetup/status");
        await SeedSetupAsync(setup =>
        {
            setup.IsAdminConfigured = true;
            setup.IsSiteConfigured = true;
            setup.IsStorageConfigured = true;
            setup.IsEmailConfigured = false;
        });
        var beforeEmail = await client.GetAsync("/api/SystemSetup/status");
        await SeedSetupAsync(setup => setup.IsEmailConfigured = true);
        var finishedSteps = await client.GetAsync("/api/SystemSetup/status");

        // Assert
        var adminOnlyBody = await ReadJsonAsync(adminOnly);
        var beforeEmailBody = await ReadJsonAsync(beforeEmail);
        var finishedStepsBody = await ReadJsonAsync(finishedSteps);
        adminOnlyBody.GetProperty("currentStep").GetString().ShouldBe("site");
        beforeEmailBody.GetProperty("currentStep").GetString().ShouldBe("email");
        beforeEmailBody.GetProperty("completedSteps").GetInt32().ShouldBe(3);
        finishedStepsBody.GetProperty("currentStep").GetString().ShouldBe("complete");
        finishedStepsBody.GetProperty("completedSteps").GetInt32().ShouldBe(4);
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET setup status still returns Ok.")]
    public async Task CheckFirstTimeSetup_PrivateSite_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/SystemSetup/status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AssertNoPrivateSiteMarker(response);
    }
}
