using System.Net;
using System.Text.Json;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.SystemSettings.TestStorageConfiguration;

[Collection("TestCollection")]
public class TestStorageConfigurationIntegrationTests : SystemSettingsHostTest
{
    public TestStorageConfigurationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, TestStorageConfiguration returns the expected status.")]
    public async Task TestStorageConfiguration_Unauthenticated_ReturnsExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/system-settings/storage/test");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the bearer token is invalid, test storage configuration returns Unauthorized.")]
    public async Task TestStorageConfiguration_InvalidBearer_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = InvalidBearerClient();

        // Act
        var response = await client.PostAsync("/api/system-settings/storage/test", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user lacks system settings, test storage configuration returns Forbidden.")]
    public async Task TestStorageConfiguration_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("storage-test-user@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/system-settings/storage/test", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the proposed provider is unknown, test storage configuration returns a failed result.")]
    public async Task TestStorageConfiguration_InvalidProvider_ReturnsFailure()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("storage-test-invalid@polybucket.test");
        var current = await ReadJsonAsync(await client.GetAsync("/api/system-settings/storage"));

        // Act
        var response = await client.PostAsync("/api/system-settings/storage/test", Json(Body(current, "tape")));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("success").GetBoolean().ShouldBeFalse();
    }

    [Fact(DisplayName = "When the saved storage settings are used, test storage configuration returns success.")]
    public async Task TestStorageConfiguration_SavedSettings_ReturnsSuccess()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await PermissionClientAsync("storage-test-ok@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/system-settings/storage/test", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadJsonAsync(response)).GetProperty("success").GetBoolean().ShouldBeTrue();
    }

    [Fact(DisplayName = "When the Admin role grant is removed, test storage configuration still returns Ok.")]
    public async Task TestStorageConfiguration_AdminWithoutRoleGrant_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await using var suspension = await SuspendAdminSystemSettingsGrantAsync();
        var session = await AdminSessionAsync("storage-test-admin@polybucket.test");
        using var client = session.Client;

        // Act
        var response = await client.PostAsync("/api/system-settings/storage/test", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static string Body(JsonElement current, string provider)
    {
        var endpoint = current.GetProperty("endpoint").GetString();
        var port = current.GetProperty("port").GetInt32();
        var bucket = current.GetProperty("bucketName").GetString();
        var accessKey = current.GetProperty("accessKey").GetString();
        return $$"""
        {"provider":"{{provider}}","endpoint":"{{endpoint}}","port":{{port}},"bucketName":"{{bucket}}","accessKey":"{{accessKey}}","region":"us-east-1"}
        """;
    }
}
