using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.SystemSettings.TestFontAwesomeLicense;

[Collection("TestCollection")]
public class TestFontAwesomeLicenseIntegrationTests : SystemSettingsHostTest
{
    public TestFontAwesomeLicenseIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, TestFontAwesomeLicense returns the expected status.")]
    public async Task TestFontAwesomeLicense_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(new HttpMethod("POST"), "/api/admin/fontawesome-settings/test-license");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user is not an admin, test Font Awesome license returns Forbidden.")]
    public async Task TestFontAwesomeLicense_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("fa-license-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/admin/fontawesome-settings/test-license", Json("""{"licenseKey":"abcdefghijklmnopqrstuvwxyz012345"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller has system settings and is not an admin, test Font Awesome license returns Forbidden.")]
    public async Task TestFontAwesomeLicense_PermissionOnly_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("fa-license-perm@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/admin/fontawesome-settings/test-license", Json("""{"licenseKey":"abcdefghijklmnopqrstuvwxyz012345"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the license key is empty or the wrong length, test Font Awesome license reports it as invalid.")]
    public async Task TestFontAwesomeLicense_InvalidKey_ReportsInvalid()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("fa-license-bad@polybucket.test");
        using var client = session.Client;

        // Act
        var empty = await client.PostAsync("/api/admin/fontawesome-settings/test-license", Json("""{"licenseKey":" "}"""));
        var shortKey = await client.PostAsync("/api/admin/fontawesome-settings/test-license", Json("""{"licenseKey":"short-key"}"""));

        // Assert
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        shortKey.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(shortKey)).GetProperty("isValid").GetBoolean().ShouldBeFalse();
    }

    [Fact(DisplayName = "When the license key is 32 characters, test Font Awesome license reports it as valid.")]
    public async Task TestFontAwesomeLicense_ValidKey_ReportsValid()
    {
        // Arrange
        await ResetStateAsync();
        var session = await AdminSessionAsync("fa-license-ok@polybucket.test");
        using var client = session.Client;
        var key = new string('b', 32);

        // Act
        var response = await client.PostAsync("/api/admin/fontawesome-settings/test-license", Json($$"""{"licenseKey":"{{key}}"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("isValid").GetBoolean().ShouldBeTrue();
    }
}
