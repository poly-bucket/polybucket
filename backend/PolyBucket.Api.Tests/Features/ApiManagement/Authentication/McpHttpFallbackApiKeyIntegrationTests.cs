using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Tests.Features.SystemSettings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.Authentication;

[Collection("TestCollection")]
public class McpHttpFallbackApiKeyIntegrationTests : SystemSettingsHostTest
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public McpHttpFallbackApiKeyIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When anonymous downloads are off, a models.download API key is authenticated for ZIP download.")]
    public async Task Download_WithModelsDownloadKey_IsAuthenticated_NotUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetDownloadPolicyAsync(allowAnonDownloads: false, enableDownloads: true);
        using var userClient = await UserClientAsync("mcp-http-dl-user@polybucket.test");
        var bearer = await CreateApiKeyBearerAsync(userClient, """["models.download"]""");
        using var client = Factory.CreateClient();
        ApplyApiKey(client, bearer);
        var missingModelId = Guid.NewGuid();

        // Act
        var response = await client.GetAsync($"/api/models/{missingModelId}/download");

        // Assert
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When anonymous downloads are off, a catalog.read API key is forbidden for ZIP download.")]
    public async Task Download_WithCatalogReadKey_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        await SetDownloadPolicyAsync(allowAnonDownloads: false, enableDownloads: true);
        using var userClient = await UserClientAsync("mcp-http-dl-ro@polybucket.test");
        var bearer = await CreateApiKeyBearerAsync(userClient, """["catalog.read"]""");
        using var client = Factory.CreateClient();
        ApplyApiKey(client, bearer);

        // Act
        var response = await client.GetAsync($"/api/models/{Guid.NewGuid()}/download");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When anonymous downloads are on, an invalid API key on ZIP download returns Unauthorized.")]
    public async Task Download_InvalidApiKey_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetDownloadPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        using var client = Factory.CreateClient();
        ApplyApiKey(client, "Bearer pb_invalid.secret");

        // Act
        var response = await client.GetAsync($"/api/models/{Guid.NewGuid()}/download");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When anonymous uploads are off, a models.write API key creates a model for the key owner.")]
    public async Task Create_WithModelsWriteKey_ReturnsCreatedForKeyOwner()
    {
        // Arrange
        await ResetStateAsync();
        await SetAnonymousUploadAllowedAsync(allowed: false);
        using var userClient = await UserClientAsync("mcp-http-up-user@polybucket.test");
        var user = await DbContext.Users.AsNoTracking().FirstAsync(u => u.Email == "mcp-http-up-user@polybucket.test");
        var bearer = await CreateApiKeyBearerAsync(userClient, """["models.write"]""");
        using var client = Factory.CreateClient();
        ApplyApiKey(client, bearer);

        var content = new MultipartFormDataContent();
        content.Add(new StringContent("API key model"), "Name");
        content.Add(new StringContent("CCBy4"), "License");
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("solid test endsolid"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(fileContent, "Files", "test.stl");

        // Act
        var response = await client.PostAsync("/api/models", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateModelResponse>(JsonOptions);
        body.ShouldNotBeNull();
        body!.Model.AuthorId.ShouldBe(user.Id);
    }

    [Fact(DisplayName = "When anonymous uploads are off, a catalog.read API key is forbidden for model create.")]
    public async Task Create_WithCatalogReadKey_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        await SetAnonymousUploadAllowedAsync(allowed: false);
        using var userClient = await UserClientAsync("mcp-http-up-ro@polybucket.test");
        var bearer = await CreateApiKeyBearerAsync(userClient, """["catalog.read"]""");
        using var client = Factory.CreateClient();
        ApplyApiKey(client, bearer);
        var content = new MultipartFormDataContent();
        content.Add(new StringContent("Name"), "Name");

        // Act
        var response = await client.PostAsync("/api/models", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When anonymous uploads are on, an invalid API key on model create returns Unauthorized.")]
    public async Task Create_InvalidApiKey_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await SetAnonymousUploadAllowedAsync(allowed: true);
        using var client = Factory.CreateClient();
        ApplyApiKey(client, "Bearer pb_invalid.secret");
        var content = new MultipartFormDataContent();
        content.Add(new StringContent("Name"), "Name");

        // Act
        var response = await client.PostAsync("/api/models", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private async Task<string> CreateApiKeyBearerAsync(HttpClient userClient, string scopesJson)
    {
        var body = "{\"name\":\"http-fallback-agent\",\"scopes\":" + scopesJson + "}";
        var create = await userClient.PostAsync("/api/api-keys", Json(body));
        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        var keyBody = await create.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var bearer = keyBody.GetProperty("bearerToken").GetString();
        bearer.ShouldNotBeNullOrWhiteSpace();
        return bearer!;
    }

    private static void ApplyApiKey(HttpClient client, string bearerToken)
    {
        client.DefaultRequestHeaders.Authorization = null;
        var token = bearerToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? bearerToken["Bearer ".Length..].Trim()
            : bearerToken.Trim();
        client.DefaultRequestHeaders.Add("X-API-Key", token);
    }

    private async Task SetDownloadPolicyAsync(bool allowAnonDownloads, bool enableDownloads)
    {
        var modelSettings = await DbContext.ModelSettings.FirstOrDefaultAsync();
        if (modelSettings == null)
        {
            modelSettings = new PolyBucket.Database.Entities.SystemSettings.ModelSettings
            {
                Id = Guid.NewGuid(),
                AllowAnonDownloads = allowAnonDownloads,
                EnableModelDownloads = enableDownloads,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            DbContext.ModelSettings.Add(modelSettings);
        }
        else
        {
            modelSettings.AllowAnonDownloads = allowAnonDownloads;
            modelSettings.EnableModelDownloads = enableDownloads;
            modelSettings.UpdatedAt = DateTime.UtcNow;
        }

        await DbContext.SaveChangesAsync();
        using var scope = Factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<PolyBucket.Api.Features.SystemSettings.Services.ISiteModelDownloadPolicy>().Invalidate();
    }

    private async Task SetAnonymousUploadAllowedAsync(bool allowed)
    {
        var modelSettings = await DbContext.ModelSettings.FirstOrDefaultAsync();
        if (modelSettings == null)
        {
            modelSettings = new PolyBucket.Database.Entities.SystemSettings.ModelSettings
            {
                Id = Guid.NewGuid(),
                AllowAnonUploads = allowed,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            DbContext.ModelSettings.Add(modelSettings);
        }
        else
        {
            modelSettings.AllowAnonUploads = allowed;
            modelSettings.UpdatedAt = DateTime.UtcNow;
        }

        await DbContext.SaveChangesAsync();
        using var scope = Factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<PolyBucket.Api.Features.SystemSettings.Services.ISiteModelUploadPolicy>().Invalidate();
    }

    private sealed class CreateModelResponse
    {
        public CreateModelModelDto Model { get; set; } = null!;
    }

    private sealed class CreateModelModelDto
    {
        public Guid Id { get; set; }
        public Guid AuthorId { get; set; }
    }
}