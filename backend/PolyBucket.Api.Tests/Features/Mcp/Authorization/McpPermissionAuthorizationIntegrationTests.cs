using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Api.Features.Mcp.Authorization;
using PolyBucket.Api.Tests.Features.SystemSettings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp.Authorization;

[Collection("TestCollection")]
public class McpPermissionAuthorizationIntegrationTests : SystemSettingsHostTest
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public McpPermissionAuthorizationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When Admin ceiling removes all key scopes, UploadModel authorization fails for the API key.")]
    public async Task TightenedCeiling_EmptyEffectivePermissions_DeniesUploadModel()
    {
        // Arrange
        await ResetStateAsync();
        var (_, adminClient) = await AdminSessionAsync("mcp-empty-admin@polybucket.test");
        var create = await adminClient.PostAsync("/api/api-keys", Json("""
            {"name":"write-agent","scopes":["models.write"]}
            """));
        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        var keyBody = await create.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var bearer = keyBody.GetProperty("bearerToken").GetString();
        bearer.ShouldNotBeNullOrWhiteSpace();

        var allowedBefore = await AuthorizePolicyAsync(bearer!, McpAuthorizationPolicies.UploadModel);
        allowedBefore.Succeeded.ShouldBeTrue();

        var tighten = await adminClient.PutAsync("/api/system-settings/api-keys", Json(AdminCeilingWithoutModelsWriteBody()));
        tighten.StatusCode.ShouldBe(HttpStatusCode.OK);

        // Act
        var deniedAfter = await AuthorizePolicyAsync(bearer!, McpAuthorizationPolicies.UploadModel);

        // Assert
        deniedAfter.Succeeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "When User ceiling shrinks partially, catalog.read remains authorized for SearchModels.")]
    public async Task PartialCeilingShrink_CatalogRead_RemainsAuthorizedForSearch()
    {
        // Arrange
        await ResetStateAsync();
        using var userClient = await UserClientAsync("mcp-partial-user@polybucket.test");
        var create = await userClient.PostAsync("/api/api-keys", Json("""
            {"name":"reader","scopes":["catalog.read","models.download"]}
            """));
        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        var keyBody = await create.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var bearer = keyBody.GetProperty("bearerToken").GetString();
        bearer.ShouldNotBeNullOrWhiteSpace();

        var policy = ApiKeyPolicyDefaults.Create();
        policy.Ceilings[nameof(ApiKeyOwnerRoleTier.User)].Scopes = ["catalog.read"];
        DbContext.SystemSettings.Add(new PolyBucket.Database.Entities.SystemSettings.SystemSetting
        {
            Key = PolyBucket.Api.Features.SystemSettings.Domain.SystemSettingKeys.ApiKeyPolicy,
            Value = JsonSerializer.Serialize(policy, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
        });
        await DbContext.SaveChangesAsync();

        // Act
        var searchAuth = await AuthorizePolicyAsync(bearer!, McpAuthorizationPolicies.SearchModels);

        // Assert
        searchAuth.Succeeded.ShouldBeTrue();
    }

    private async Task<AuthorizationResult> AuthorizePolicyAsync(
        string bearerToken,
        string policyName)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        httpContext.Request.Headers.Authorization = bearerToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? bearerToken
            : $"Bearer {bearerToken}";

        var authService = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var authResult = await authService.AuthenticateAsync(
            httpContext,
            ApiKeyAuthenticationDefaults.AuthenticationScheme);
        authResult.Succeeded.ShouldBeTrue();

        var authorizationService = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        return await authorizationService.AuthorizeAsync(authResult.Principal!, policyName);
    }

    private static string AdminCeilingWithoutModelsWriteBody() => """
        {
          "creationAudience": "allUsers",
          "ceilings": {
            "User": { "maxAuthLevel": "read", "scopes": ["catalog.read","models.download"] },
            "Moderator": { "maxAuthLevel": "write", "scopes": ["catalog.read","models.download","account.read","comments.write"] },
            "Admin": { "maxAuthLevel": "admin", "scopes": ["catalog.read","models.download","account.read","comments.write"] }
          }
        }
        """;
}