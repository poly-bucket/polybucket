using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateAuthenticationSettings;

[Collection("TestCollection")]
public class UpdateAuthenticationSettingsIntegrationTests : SystemSettingsHostTest
{
    public UpdateAuthenticationSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateAuthenticationSettings returns the expected status.")]
    public async Task UpdateAuthenticationSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/system-settings/auth")
        {
            Content = Json(ValidBody())
        };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, update authentication settings returns Unauthorized.")]
    public async Task UpdateAuthenticationSettings_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.PutAsync("/api/system-settings/auth", Json(ValidBody()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, update authentication settings returns Forbidden.")]
    public async Task UpdateAuthenticationSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("auth-put-user@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/auth", Json(ValidBody()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When both login methods are disabled, update authentication settings returns BadRequest.")]
    public async Task UpdateAuthenticationSettings_Invalid_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("auth-put-invalid@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/auth", Json("""
            {"loginMethod":"Email","allowEmailLogin":false,"allowUsernameLogin":false,"maxFailedLoginAttempts":5,"lockoutDurationMinutes":15,"passwordMinLength":8}
            """));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When authentication settings are valid, GET authentication settings returns the saved values.")]
    public async Task UpdateAuthenticationSettings_Valid_IsReturnedByGet()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("auth-put-valid@polybucket.test");

        // Act
        var update = await client.PutAsync("/api/system-settings/auth", Json(ValidBody()));
        var read = await client.GetAsync("/api/system-settings/auth");

        // Assert
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(read);
        body.GetProperty("allowUsernameLogin").GetBoolean().ShouldBeTrue();
        body.GetProperty("allowEmailLogin").GetBoolean().ShouldBeTrue();
    }

    [Fact(DisplayName = "When the Admin role grant is removed, update authentication settings still returns Ok.")]
    public async Task UpdateAuthenticationSettings_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("auth-put-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PutAsync("/api/system-settings/auth", Json(ValidBody()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static string ValidBody() => """
        {"loginMethod":"Both","allowEmailLogin":true,"allowUsernameLogin":true,"maxFailedLoginAttempts":5,"lockoutDurationMinutes":15,"requireStrongPasswords":true,"passwordMinLength":10}
        """;
}
