using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetTokenSettings;

[Collection("TestCollection")]
public class GetTokenSettingsIntegrationTests : SystemSettingsHostTest
{
    public GetTokenSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetTokenSettings returns the expected status.")]
    public async Task GetTokenSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/system-settings/token");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, GET token settings returns Unauthorized.")]
    public async Task GetTokenSettings_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/token");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, GET token settings returns Forbidden.")]
    public async Task GetTokenSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("token-get-user@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/token");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings, GET token settings returns Ok.")]
    public async Task GetTokenSettings_Permission_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("token-get-perm@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/token");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("accessTokenExpiryHours").GetInt32().ShouldBeGreaterThan(0);
    }

    [Fact(DisplayName = "When the Admin role grant is removed, GET token settings still returns Ok.")]
    public async Task GetTokenSettings_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("token-get-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/system-settings/token");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET token settings returns Unauthorized with the site access marker.")]
    public async Task GetTokenSettings_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/token");

        // Assert
        AssertPrivateSiteDenied(response);
    }
}
