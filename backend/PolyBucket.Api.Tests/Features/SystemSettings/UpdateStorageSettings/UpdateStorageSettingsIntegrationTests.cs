using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.UpdateStorageSettings;

[Collection("TestCollection")]
public class UpdateStorageSettingsIntegrationTests : SystemSettingsHostTest
{
    public UpdateStorageSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, UpdateStorageSettings returns the expected status.")]
    public async Task UpdateStorageSettings_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/system-settings/storage");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, update storage settings returns Unauthorized.")]
    public async Task UpdateStorageSettings_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.PutAsync("/api/system-settings/storage", Json("""{"provider":"silo"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, update storage settings returns Forbidden.")]
    public async Task UpdateStorageSettings_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("storage-put-user@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/storage", Json("""{"provider":"silo","endpoint":"localhost","port":9000,"bucketName":"bucket","accessKey":"key"}"""));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the storage provider is unknown, update storage settings returns BadRequest.")]
    public async Task UpdateStorageSettings_InvalidProvider_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("storage-put-invalid@polybucket.test");
        var current = await ReadJsonAsync(await client.GetAsync("/api/system-settings/storage"));

        // Act
        var response = await client.PutAsync("/api/system-settings/storage", Json(Body(current, "tape", current.GetProperty("region").GetString() ?? "us-east-1")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When storage settings are valid, GET storage settings returns the saved region.")]
    public async Task UpdateStorageSettings_Valid_IsReturnedByGet()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("storage-put-valid@polybucket.test");
        var current = await ReadJsonAsync(await client.GetAsync("/api/system-settings/storage"));

        // Act
        var update = await client.PutAsync("/api/system-settings/storage", Json(Body(current, current.GetProperty("provider").GetString() ?? "silo", "eu-west-1")));
        var read = await client.GetAsync("/api/system-settings/storage");

        // Assert
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(read)).GetProperty("region").GetString().ShouldBe("eu-west-1");
        DbContext.ChangeTracker.Clear();
        (await DbContext.SystemSettings.AsNoTracking().SingleAsync(item => item.Key == StorageSystemSettingKeys.Region)).Value.ShouldBe("eu-west-1");
    }

    [Fact(DisplayName = "When the Admin role grant is removed, update storage settings still returns Ok.")]
    public async Task UpdateStorageSettings_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("storage-put-admin@polybucket.test");
        using var client = session.Client;
        var current = await ReadJsonAsync(await client.GetAsync("/api/system-settings/storage"));

        // Act
        var response = await client.PutAsync(
            "/api/system-settings/storage",
            Json(Body(current, current.GetProperty("provider").GetString() ?? "silo", "us-east-1")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static string Body(JsonElement current, string provider, string region)
    {
        var endpoint = current.GetProperty("endpoint").GetString();
        var port = current.GetProperty("port").GetInt32();
        var useSsl = current.GetProperty("useSsl").GetBoolean() ? "true" : "false";
        var bucket = current.GetProperty("bucketName").GetString();
        var accessKey = current.GetProperty("accessKey").GetString();
        var forcePathStyle = current.GetProperty("forcePathStyle").GetBoolean() ? "true" : "false";
        return $$"""
        {"provider":"{{provider}}","endpoint":"{{endpoint}}","port":{{port}},"useSsl":{{useSsl}},"bucketName":"{{bucket}}","accessKey":"{{accessKey}}","region":"{{region}}","forcePathStyle":{{forcePathStyle}}}
        """;
    }
}
