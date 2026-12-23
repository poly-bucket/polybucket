using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PolyBucket.Api.Tests.Features.SystemSettings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp;

[Collection("TestCollection")]
public class McpRateLimitIntegrationTests : SystemSettingsHostTest
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public McpRateLimitIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When MCP is called without credentials, the endpoint returns Unauthorized.")]
    public async Task Mcp_Unauthenticated_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await PostMcpAsync(client, bearerToken: null, xApiKey: null, McpInitializeBody());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When an API key with catalog.read calls search_models, the MCP endpoint does not return Unauthorized.")]
    public async Task Mcp_SearchModels_WithApiKey_Succeeds()
    {
        // Arrange
        await ResetStateAsync();
        using var userClient = await UserClientAsync("mcp-search-user@polybucket.test");
        var create = await userClient.PostAsync("/api/api-keys", Json("""
            {"name":"search-agent","scopes":["catalog.read"]}
            """));
        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        var keyBody = await create.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var bearer = keyBody.GetProperty("bearerToken").GetString();
        bearer.ShouldNotBeNullOrWhiteSpace();

        using var mcpClient = Factory.CreateClient();

        // Act
        var response = await PostMcpAsync(
            mcpClient,
            bearerToken: bearer,
            xApiKey: null,
            McpSearchModelsBody());

        // Assert
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
    }

    [Fact(DisplayName = "When X-API-Key carries the token, MCP accepts the catalog.read key for initialize.")]
    public async Task Mcp_Initialize_WithXApiKeyHeader_AcceptsKey()
    {
        // Arrange
        await ResetStateAsync();
        using var userClient = await UserClientAsync("mcp-xkey-user@polybucket.test");
        var create = await userClient.PostAsync("/api/api-keys", Json("""
            {"name":"xkey-agent","scopes":["catalog.read"]}
            """));
        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        var keyBody = await create.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var bearer = keyBody.GetProperty("bearerToken").GetString();
        bearer.ShouldNotBeNullOrWhiteSpace();

        using var mcpClient = Factory.CreateClient();

        // Act
        var response = await PostMcpAsync(
            mcpClient,
            bearerToken: null,
            xApiKey: bearer,
            McpInitializeBody());

        // Assert
        response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When an admin key exceeds its hourly limit on MCP, the second request returns 429 with Retry-After.")]
    public async Task Mcp_ExceedsPerKeyHourlyLimit_Returns429WithRetryAfter()
    {
        // Arrange
        await ResetStateAsync();
        var (_, adminClient) = await AdminSessionAsync("mcp-limit-admin@polybucket.test");
        var create = await adminClient.PostAsync("/api/api-keys", Json("""
            {"name":"limited-agent","scopes":["catalog.read"],"rateLimitPerHour":1,"rateLimitPerDay":0}
            """));
        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        var keyBody = await create.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var bearer = keyBody.GetProperty("bearerToken").GetString();
        bearer.ShouldNotBeNullOrWhiteSpace();

        using var mcpClient = Factory.CreateClient();

        // Act
        var first = await PostMcpAsync(mcpClient, bearer, null, McpInitializeBody());
        var second = await PostMcpAsync(mcpClient, bearer, null, McpInitializeBody());

        // Assert
        first.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
        second.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        second.Headers.Contains("Retry-After").ShouldBeTrue();
        var retryAfterSeconds = int.Parse(second.Headers.GetValues("Retry-After").Single());
        retryAfterSeconds.ShouldBeGreaterThanOrEqualTo(1);
        retryAfterSeconds.ShouldBeLessThanOrEqualTo(3600);
    }

    private static object McpInitializeBody() => new
    {
        jsonrpc = "2.0",
        id = 1,
        method = "initialize",
        @params = new
        {
            protocolVersion = "2024-11-05",
            capabilities = new { },
            clientInfo = new { name = "polybucket-test", version = "1.0.0" }
        }
    };

    private static object McpSearchModelsBody() => new
    {
        jsonrpc = "2.0",
        id = 2,
        method = "tools/call",
        @params = new
        {
            name = "search_models",
            arguments = new { query = "test", page = 1, pageSize = 5 }
        }
    };

    private static async Task<HttpResponseMessage> PostMcpAsync(
        HttpClient client,
        string? bearerToken,
        string? xApiKey,
        object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            var token = bearerToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? bearerToken
                : $"Bearer {bearerToken}";
            request.Headers.Authorization = AuthenticationHeaderValue.Parse(token);
        }

        if (!string.IsNullOrWhiteSpace(xApiKey))
        {
            request.Headers.Add("X-API-Key", xApiKey);
        }

        return await client.SendAsync(request);
    }
}