using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.ApplyStorageSetup;

[Collection("TestCollection")]
public class ApplyStorageSetupIntegrationTests : SystemSettingsHostTest
{
    public ApplyStorageSetupIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, ApplyStorageSetup returns the expected status.")]
    public async Task ApplyStorageSetup_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("POST"), "/api/SystemSetup/apply-storage");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, apply storage setup returns Forbidden.")]
    public async Task ApplyStorageSetup_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("apply-storage-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/SystemSetup/apply-storage", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When storage is not configured, apply storage setup returns BadRequest.")]
    public async Task ApplyStorageSetup_NotConfigured_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.IsStorageConfigured = false);
        var session = await AdminSessionAsync("apply-storage-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/SystemSetup/apply-storage", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadJsonAsync(response)).GetProperty("restartScheduled").GetBoolean().ShouldBeFalse();
    }

    [Fact(DisplayName = "When ADMIN_SYSTEM_SETTINGS is granted and storage is not configured, apply storage setup returns BadRequest.")]
    public async Task ApplyStorageSetup_PermissionHolder_ReachesPreconditionCheck()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.IsStorageConfigured = false);
        using var client = await PermissionClientAsync("apply-storage-perm@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/SystemSetup/apply-storage", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
