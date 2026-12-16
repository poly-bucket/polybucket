using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetAuthenticationSettings;

[Collection("TestCollection")]
public class GetAuthenticationSettingsIntegrationTests : SystemSettingsHostTest
{
    public GetAuthenticationSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetAuthenticationSettings returns the expected status.")]
    public async Task GetAuthenticationSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/system-settings/auth");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, GET authentication settings returns Unauthorized.")]
    public async Task GetAuthenticationSettings_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/auth");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, GET authentication settings returns Forbidden.")]
    public async Task GetAuthenticationSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("auth-get-user@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/auth");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings, GET authentication settings returns Ok.")]
    public async Task GetAuthenticationSettings_Permission_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("auth-get-perm@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/system-settings/auth");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("allowEmailLogin").GetBoolean().ShouldBeTrue();
    }

    [Fact(DisplayName = "When the Admin role grant is removed, GET authentication settings still returns Ok.")]
    public async Task GetAuthenticationSettings_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("auth-get-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/system-settings/auth");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, an anonymous GET authentication settings returns Unauthorized with the site access marker.")]
    public async Task GetAuthenticationSettings_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = AnonymousClient();

        // Act
        var response = await client.GetAsync("/api/system-settings/auth");

        // Assert
        AssertPrivateSiteDenied(response);
    }
}
