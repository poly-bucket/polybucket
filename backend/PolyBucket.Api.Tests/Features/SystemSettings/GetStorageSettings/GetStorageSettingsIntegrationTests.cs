using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetStorageSettings;

[Collection("TestCollection")]
public class GetStorageSettingsIntegrationTests : SystemSettingsHostTest
{
    public GetStorageSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetStorageSettings returns the expected status.")]
    public async Task GetStorageSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/system-settings/storage");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, GET storage settings returns Unauthorized.")]
    public async Task GetStorageSettings_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/storage");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, GET storage settings returns Forbidden.")]
    public async Task GetStorageSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("storage-get-user@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/storage");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings, GET storage settings returns Ok.")]
    public async Task GetStorageSettings_Permission_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("storage-get-perm@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/storage");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("provider").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "When the Admin role grant is removed, GET storage settings still returns Ok.")]
    public async Task GetStorageSettings_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("storage-get-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/system-settings/storage");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET storage settings returns Unauthorized with the site access marker.")]
    public async Task GetStorageSettings_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/storage");

        // Assert
        AssertPrivateSiteDenied(response);
    }
}
