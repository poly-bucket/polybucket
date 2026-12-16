using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetStorageProviders;

[Collection("TestCollection")]
public class GetStorageProvidersIntegrationTests : SystemSettingsHostTest
{
    public GetStorageProvidersIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetStorageProviders returns the expected status.")]
    public async Task GetStorageProviders_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/system-settings/storage/providers");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, GET storage providers returns Unauthorized.")]
    public async Task GetStorageProviders_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/storage/providers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, GET storage providers returns Forbidden.")]
    public async Task GetStorageProviders_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("providers-user@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/storage/providers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings, GET storage providers returns the provider list.")]
    public async Task GetStorageProviders_Permission_ReturnsProviders()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("providers-perm@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/storage/providers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldContain("silo");
        json.ShouldContain("minio");
    }

    [Fact(DisplayName = "When the Admin role grant is removed, GET storage providers still returns Ok.")]
    public async Task GetStorageProviders_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("providers-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/system-settings/storage/providers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET storage providers returns Unauthorized with the site access marker.")]
    public async Task GetStorageProviders_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/storage/providers");

        // Assert
        AssertPrivateSiteDenied(response);
    }
}
