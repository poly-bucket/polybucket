using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.CompleteFirstTimeSetup;

[Collection("TestCollection")]
public class CompleteFirstTimeSetupIntegrationTests : SystemSettingsHostTest
{
    public CompleteFirstTimeSetupIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, CompleteFirstTimeSetup returns the expected status.")]
    public async Task CompleteFirstTimeSetup_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("POST"), "/api/SystemSetup/complete");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, complete first-time setup returns Forbidden.")]
    public async Task CompleteFirstTimeSetup_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("complete-setup-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/SystemSetup/complete", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When no setup row exists, complete first-time setup returns BadRequest.")]
    public async Task CompleteFirstTimeSetup_NoRow_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("complete-setup-missing@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/SystemSetup/complete", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When admin, site, or storage setup is missing, complete first-time setup returns BadRequest.")]
    public async Task CompleteFirstTimeSetup_MissingRequiredFlag_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("complete-setup-flags@polybucket.test");
        using var client = session.Client;

        // Act
        await SeedSetupAsync(setup =>
        {
            setup.IsAdminConfigured = false;
            setup.IsSiteConfigured = true;
            setup.IsStorageConfigured = true;
        });
        var missingAdmin = await client.PostAsync("/api/SystemSetup/complete", null);
        await SeedSetupAsync(setup =>
        {
            setup.IsAdminConfigured = true;
            setup.IsSiteConfigured = false;
            setup.IsStorageConfigured = true;
        });
        var missingSite = await client.PostAsync("/api/SystemSetup/complete", null);
        await SeedSetupAsync(setup =>
        {
            setup.IsAdminConfigured = true;
            setup.IsSiteConfigured = true;
            setup.IsStorageConfigured = false;
        });
        var missingStorage = await client.PostAsync("/api/SystemSetup/complete", null);

        // Assert
        missingAdmin.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missingSite.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missingStorage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When admin, site, and storage are configured, complete first-time setup finishes without email setup.")]
    public async Task CompleteFirstTimeSetup_RequiredFlags_Completes()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("complete-setup-ok@polybucket.test");
        using var client = session.Client;
        DbContext.ChangeTracker.Clear();
        var user = await DbContext.Users.SingleAsync(item => item.Id == session.User.Id);
        user.HasCompletedFirstTimeSetup = false;
        await DbContext.SaveChangesAsync();
        await SeedSetupAsync(setup =>
        {
            setup.IsFirstTimeSetup = true;
            setup.IsAdminConfigured = true;
            setup.IsSiteConfigured = true;
            setup.IsStorageConfigured = true;
            setup.IsEmailConfigured = false;
        });

        // Act
        var response = await client.PostAsync("/api/SystemSetup/complete", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var setup = await DbContext.SystemSetups.AsNoTracking().SingleAsync();
        setup.IsFirstTimeSetup.ShouldBeFalse();
        setup.SetupCompletedByUserId.ShouldBe(session.User.Id);
        setup.IsEmailConfigured.ShouldBeFalse();
        (await DbContext.Users.AsNoTracking().SingleAsync(item => item.Id == session.User.Id))
            .HasCompletedFirstTimeSetup.ShouldBeTrue();
    }
}
