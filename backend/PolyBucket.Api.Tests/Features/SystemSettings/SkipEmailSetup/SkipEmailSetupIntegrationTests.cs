using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.SkipEmailSetup;

[Collection("TestCollection")]
public class SkipEmailSetupIntegrationTests : SystemSettingsHostTest
{
    public SkipEmailSetupIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, SkipEmailSetup returns the expected status.")]
    public async Task SkipEmailSetup_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("POST"), "/api/SystemSetup/skip-email");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, skip email setup returns Forbidden.")]
    public async Task SkipEmailSetup_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("skip-email-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/SystemSetup/skip-email", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When no setup row exists, skip email setup returns BadRequest.")]
    public async Task SkipEmailSetup_NoRow_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("skip-email-missing@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/SystemSetup/skip-email", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When first-time setup is already finished, skip email setup returns BadRequest.")]
    public async Task SkipEmailSetup_NotFirstTime_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.IsFirstTimeSetup = false);
        var session = await AdminSessionAsync("skip-email-done@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/SystemSetup/skip-email", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When first-time setup is active, skip email setup marks email as configured.")]
    public async Task SkipEmailSetup_Active_SetsEmailConfigured()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup =>
        {
            setup.IsFirstTimeSetup = true;
            setup.IsEmailConfigured = false;
        });
        var session = await AdminSessionAsync("skip-email-ok@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/SystemSetup/skip-email", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.SystemSetups.AsNoTracking().SingleAsync()).IsEmailConfigured.ShouldBeTrue();
    }
}
