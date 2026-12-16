using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.GetFontAwesomeProEnabled;

[Collection("TestCollection")]
public class GetFontAwesomeProEnabledIntegrationTests : SystemSettingsHostTest
{
    public GetFontAwesomeProEnabledIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, GetFontAwesomeProEnabled returns the expected status.")]
    public async Task GetFontAwesomeProEnabled_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("GET"), "/api/admin/fontawesome-settings/pro-enabled");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, GET Font Awesome pro-enabled returns Forbidden.")]
    public async Task GetFontAwesomeProEnabled_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("fa-pro-user@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/admin/fontawesome-settings/pro-enabled");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings and is not an admin, GET Font Awesome pro-enabled returns Forbidden.")]
    public async Task GetFontAwesomeProEnabled_PermissionOnly_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("fa-pro-perm@polybucket.test");

        // Act
        var response = await client.GetAsync("/api/admin/fontawesome-settings/pro-enabled");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin reads pro-enabled, the response follows the saved flag.")]
    public async Task GetFontAwesomeProEnabled_Admin_ReturnsSavedFlag()
    {
        // Arrange
        await ResetStateAsync();
        DbContext.FontAwesomeSettings.Add(new FontAwesomeSettings
        {
            Id = Guid.NewGuid(),
            IsProEnabled = true
        });
        await DbContext.SaveChangesAsync();
        var session = await AdminSessionAsync("fa-pro-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.GetAsync("/api/admin/fontawesome-settings/pro-enabled");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        bool.Parse(await response.Content.ReadAsStringAsync()).ShouldBeTrue();
    }
}
