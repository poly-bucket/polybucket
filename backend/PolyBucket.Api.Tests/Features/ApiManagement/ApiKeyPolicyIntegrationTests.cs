using System.Net;
using System.Text.Json;
using Shouldly;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Api.Features.SystemSettings.Domain;
using PolyBucket.Database.Entities.SystemSettings;
using PolyBucket.Api.Tests.Features.SystemSettings;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement;

[Collection("TestCollection")]
public class ApiKeyPolicyIntegrationTests : SystemSettingsHostTest
{
    public ApiKeyPolicyIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When unauthenticated, update API key policy returns Unauthorized.")]
    public async Task UpdatePolicy_Unauthenticated_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsync("/api/system-settings/api-keys", Json("{}"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user lacks admin settings, update API key policy returns Forbidden.")]
    public async Task UpdatePolicy_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("apikey-policy-user@polybucket.test");

        // Act
        var response = await client.PutAsync("/api/system-settings/api-keys", Json(ValidPolicyBody()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin updates policy, GET returns the saved audience.")]
    public async Task UpdatePolicy_Admin_Persisted()
    {
        // Arrange
        await ResetStateAsync();
        var (_, client) = await AdminSessionAsync("apikey-policy-admin@polybucket.test");

        // Act
        var update = await client.PutAsync("/api/system-settings/api-keys", Json(ValidPolicyBody()));
        var read = await client.GetAsync("/api/system-settings/api-keys");

        // Assert
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(read);
        body.GetProperty("creationAudience").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact(DisplayName = "When audience is Admins only, a user create returns Forbidden.")]
    public async Task CreateKey_UserWhenAdminsOnly_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var (_, adminClient) = await AdminSessionAsync("apikey-create-admin@polybucket.test");
        await adminClient.PutAsync("/api/system-settings/api-keys", Json(AdminsOnlyPolicyBody()));
        using var userClient = await UserClientAsync("apikey-create-user@polybucket.test");

        // Act
        var response = await userClient.PostAsync("/api/api-keys", Json("""
            {"name":"k","scopes":["catalog.read"]}
            """));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a user exceeds the read ceiling, create returns BadRequest.")]
    public async Task CreateKey_WriteScopeOnUser_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("apikey-create-write@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/api-keys", Json("""
            {"name":"k","scopes":["models.write"]}
            """));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When scopes are allowed, user create returns Created.")]
    public async Task CreateKey_ValidScope_Returns201()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await UserClientAsync("apikey-create-valid@polybucket.test");

        // Act
        var response = await client.PostAsync("/api/api-keys", Json("""
            {"name":"Agent","scopes":["catalog.read"]}
            """));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact(DisplayName = "When user ceiling shrinks, list shows saved and effective scopes.")]
    public async Task ListKeys_PolicyTightened_ShowsEffectiveScopes()
    {
        // Arrange
        await ResetStateAsync();
        using var userClient = await UserClientAsync("apikey-list-user@polybucket.test");
        var create = await userClient.PostAsync("/api/api-keys", Json("""
            {"name":"k","scopes":["catalog.read","models.download"]}
            """));
        create.StatusCode.ShouldBe(HttpStatusCode.Created);

        var policy = ApiKeyPolicyDefaults.Create();
        policy.Ceilings[nameof(ApiKeyOwnerRoleTier.User)].Scopes = ["models.download"];
        DbContext.SystemSettings.Add(new SystemSetting
        {
            Key = SystemSettingKeys.ApiKeyPolicy,
            Value = JsonSerializer.Serialize(policy, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
        });
        await DbContext.SaveChangesAsync();

        // Act
        var list = await userClient.GetAsync("/api/api-keys");

        // Assert
        list.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadJsonAsync(list);
        body.GetArrayLength().ShouldBeGreaterThan(0);
        var first = body[0];
        first.GetProperty("scopes").GetArrayLength().ShouldBe(2);
        first.GetProperty("effectiveScopes").GetArrayLength().ShouldBe(1);
    }

    private static string ValidPolicyBody() => """
        {
          "creationAudience": "allUsers",
          "ceilings": {
            "User": { "maxAuthLevel": "read", "scopes": ["catalog.read","models.download"] },
            "Moderator": { "maxAuthLevel": "write", "scopes": ["catalog.read","models.download","account.read","comments.write"] },
            "Admin": { "maxAuthLevel": "admin", "scopes": ["catalog.read","models.download","account.read","comments.write","models.write"] }
          }
        }
        """;

    private static string AdminsOnlyPolicyBody() => """
        {
          "creationAudience": "admins",
          "ceilings": {
            "User": { "maxAuthLevel": "read", "scopes": ["catalog.read","models.download"] },
            "Moderator": { "maxAuthLevel": "write", "scopes": ["catalog.read","models.download","account.read","comments.write"] },
            "Admin": { "maxAuthLevel": "admin", "scopes": ["catalog.read","models.download","account.read","comments.write","models.write"] }
          }
        }
        """;
}