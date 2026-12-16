using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateTokenSettings;

[Collection("TestCollection")]
public class UpdateTokenSettingsIntegrationTests : SystemSettingsHostTest
{
    public UpdateTokenSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateTokenSettings returns the expected status.")]
    public async Task UpdateTokenSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/system-settings/token")
        {
            Content = Json(Body(1, 7))
        };

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, update token settings returns Unauthorized.")]
    public async Task UpdateTokenSettings_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.PutAsync("/api/system-settings/token", Json(Body(1, 7)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, update token settings returns Forbidden.")]
    public async Task UpdateTokenSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("token-put-user@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/token", Json(Body(1, 7)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When access hours are 0 or 25, update token settings returns BadRequest.")]
    public async Task UpdateTokenSettings_InvalidHours_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("token-put-hours@polybucket.test");

        // Act
        var zero = await client.PutAsync("/api/system-settings/token", Json(Body(0, 7)));
        var high = await client.PutAsync("/api/system-settings/token", Json(Body(25, 7)));

        // Assert
        zero.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        high.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When refresh days are 0 or 366, update token settings returns BadRequest.")]
    public async Task UpdateTokenSettings_InvalidDays_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("token-put-days@polybucket.test");

        // Act
        var zero = await client.PutAsync("/api/system-settings/token", Json(Body(1, 0)));
        var high = await client.PutAsync("/api/system-settings/token", Json(Body(1, 366)));

        // Assert
        zero.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        high.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When access hours are 1 or 24 and refresh days are 1 or 365, GET token settings returns the saved values.")]
    public async Task UpdateTokenSettings_Boundaries_Persist()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("token-put-bounds@polybucket.test");

        // Act
        var low = await client.PutAsync("/api/system-settings/token", Json(Body(1, 1)));
        var lowRead = await client.GetAsync("/api/system-settings/token");
        var high = await client.PutAsync("/api/system-settings/token", Json(Body(24, 365)));
        var highRead = await client.GetAsync("/api/system-settings/token");

        // Assert
        low.StatusCode.ShouldBe(HttpStatusCode.OK);
        high.StatusCode.ShouldBe(HttpStatusCode.OK);
        var lowBody = await ReadJsonAsync(lowRead);
        lowBody.GetProperty("accessTokenExpiryHours").GetInt32().ShouldBe(1);
        lowBody.GetProperty("refreshTokenExpiryDays").GetInt32().ShouldBe(1);
        var highBody = await ReadJsonAsync(highRead);
        highBody.GetProperty("accessTokenExpiryHours").GetInt32().ShouldBe(24);
        highBody.GetProperty("refreshTokenExpiryDays").GetInt32().ShouldBe(365);
    }

    [Fact(DisplayName = "When the Admin role grant is removed, update token settings still returns Ok.")]
    public async Task UpdateTokenSettings_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("token-put-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PutAsync("/api/system-settings/token", Json(Body(2, 8)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static string Body(int hours, int days) =>
        $$"""{"accessTokenExpiryHours":{{hours}},"refreshTokenExpiryDays":{{days}},"enableRefreshTokens":true}""";
}
