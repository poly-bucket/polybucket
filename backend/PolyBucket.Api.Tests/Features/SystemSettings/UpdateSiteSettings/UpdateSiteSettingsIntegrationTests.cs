using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateSiteSettings;

[Collection("TestCollection")]
public class UpdateSiteSettingsIntegrationTests : SystemSettingsHostTest
{
    public UpdateSiteSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateSiteSettings returns the expected status.")]
    public async Task UpdateSiteSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("POST"), "/api/SystemSetup/site-settings");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, update site settings returns Forbidden.")]
    public async Task UpdateSiteSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("update-site-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/SystemSetup/site-settings", Json(SiteBody(allowPublicBrowsing: true)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When ADMIN_SYSTEM_SETTINGS is granted on a custom role, update site settings returns Ok.")]
    public async Task UpdateSiteSettings_PermissionHolder_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("update-site-perm@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/SystemSetup/site-settings", Json(SiteBody(allowPublicBrowsing: true, siteName: "Perm Site")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When DefaultUserRole is unknown, update site settings returns BadRequest.")]
    public async Task UpdateSiteSettings_UnknownDefaultRole_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("update-site-role@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync(
            "/api/SystemSetup/site-settings",
            Json(SiteBody(allowPublicBrowsing: true, defaultUserRole: "NoSuchRole")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When AllowedFileTypes include an executable extension, update site settings returns BadRequest.")]
    public async Task UpdateSiteSettings_UnsafeAllowedFileTypes_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("update-site-files@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync(
            "/api/SystemSetup/site-settings",
            Json(SiteBody(allowPublicBrowsing: true, allowedFileTypes: ".stl,.exe")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When no setup row exists, update site settings creates one.")]
    public async Task UpdateSiteSettings_NoRow_CreatesSetup()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("update-site-create@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/SystemSetup/site-settings", Json(SiteBody(allowPublicBrowsing: true, siteName: "Created Site")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.SystemSetups.AsNoTracking().SingleAsync()).SiteName.ShouldBe("Created Site");
    }

    [Fact(DisplayName = "When federation is enabled without an instance name, update site settings returns BadRequest.")]
    public async Task UpdateSiteSettings_FederationWithoutInstanceName_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("update-site-fed@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync(
            "/api/SystemSetup/site-settings",
            Json(SiteBody(allowPublicBrowsing: true, enableFederation: true, instanceName: "")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When federation is enabled and the invite code is blank, update site settings creates a code.")]
    public async Task UpdateSiteSettings_Federation_CreatesInviteCode()
    {
        // Arrange
        await ResetStateAsync();
        await SeedSetupAsync(setup => setup.FederationInviteCode = string.Empty);
        var session = await AdminSessionAsync("update-site-code@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync(
            "/api/SystemSetup/site-settings",
            Json(SiteBody(allowPublicBrowsing: true, enableFederation: true, instanceName: "Node")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        (await DbContext.SystemSetups.AsNoTracking().SingleAsync()).FederationInviteCode.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "When public browsing changes, the next anonymous request follows the new value.")]
    public async Task UpdateSiteSettings_PublicBrowsing_IsVisible()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("update-site-public@polybucket.test");
        using var client = session.Client;
        using var anonymous = AnonymousClient();

        // Act
        var update = await client.PostAsync("/api/SystemSetup/site-settings", Json(SiteBody(allowPublicBrowsing: false)));
        var models = await anonymous.GetAsync("/api/models");

        // Assert
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        AssertPrivateSiteDenied(models);
    }

    private static string SiteBody(
        bool allowPublicBrowsing,
        string siteName = "Edge Site",
        bool enableFederation = false,
        string instanceName = "",
        string defaultUserRole = "User",
        string allowedFileTypes = ".stl,.obj")
    {
        return $$"""
        {
          "siteName": "{{siteName}}",
          "contactEmail": "admin@polybucket.test",
          "allowedFileTypes": "{{allowedFileTypes}}",
          "defaultUserRole": "{{defaultUserRole}}",
          "maxFileSizeBytes": 104857600,
          "maxFilesPerUpload": 5,
          "maxFailedLoginAttempts": 5,
          "lockoutDurationMinutes": 15,
          "passwordMinLength": 8,
          "allowPublicBrowsing": {{(allowPublicBrowsing ? "true" : "false")}},
          "enableFederation": {{(enableFederation ? "true" : "false")}},
          "instanceName": "{{instanceName}}"
        }
        """;
    }
}
