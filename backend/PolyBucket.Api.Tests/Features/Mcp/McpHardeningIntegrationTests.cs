using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using PolyBucket.Api.Tests.Features.SystemSettings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp;

[Collection("TestCollection")]
public class McpHardeningIntegrationTests : SystemSettingsHostTest
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public McpHardeningIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When expiresAt is in the past, POST /api/api-keys returns 400.")]
    public async Task CreateApiKey_PastExpiresAt_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var userClient = await UserClientAsync("past-expiry-user@polybucket.test");
        var past = DateTime.UtcNow.AddDays(-1).ToString("O");

        // Act
        var response = await userClient.PostAsync("/api/api-keys", Json($$"""
            {"name":"expired","scopes":["catalog.read"],"expiresAt":"{{past}}"}
            """));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When MCP host validation fails, POST /mcp returns 400.")]
    public async Task Mcp_InvalidHost_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await using var hostFactory = Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Mcp:Enabled"] = "true",
                    ["Mcp:EndpointPath"] = "/mcp",
                    ["Mcp:AllowedHosts:0"] = "trusted.example.com"
                });
            });
        });

        using var userClient = await UserClientAsync("host-guard-user@polybucket.test");
        var create = await userClient.PostAsync("/api/api-keys", Json("""
            {"name":"host-agent","scopes":["catalog.read"]}
            """));
        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        var keyBody = await create.Content.ReadFromJsonAsync<JsonElement>(JsonOptions);
        var bearer = keyBody.GetProperty("bearerToken").GetString();
        bearer.ShouldNotBeNullOrWhiteSpace();

        using var mcpClient = hostFactory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = JsonContent.Create(McpInitializeBody(), options: JsonOptions)
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Host = "evil.example.com";
        request.Headers.Authorization = AuthenticationHeaderValue.Parse(
            bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? bearer : $"Bearer {bearer}");

        // Act
        var response = await mcpClient.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When MCP CORS is configured, OPTIONS /mcp echoes the allowed origin.")]
    public async Task Mcp_Options_AllowedOrigin_ReflectsCorsHeader()
    {
        // Arrange
        await ResetStateAsync();
        const string origin = "https://mcp-client.example.com";
        await using var corsFactory = Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Mcp:Enabled"] = "true",
                    ["Mcp:EndpointPath"] = "/mcp",
                    ["Mcp:CorsAllowedOrigins:0"] = origin
                });
            });
        });

        using var client = corsFactory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Options, "/mcp");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowed).ShouldBeTrue();
        allowed!.Single().ShouldBe(origin);
    }

    [Fact(DisplayName = "When MCP CORS is configured, OPTIONS /mcp rejects unknown origins.")]
    public async Task Mcp_Options_UnknownOrigin_OmitsAllowOrigin()
    {
        // Arrange
        await ResetStateAsync();
        await using var corsFactory = Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Mcp:Enabled"] = "true",
                    ["Mcp:EndpointPath"] = "/mcp",
                    ["Mcp:CorsAllowedOrigins:0"] = "https://mcp-client.example.com"
                });
            });
        });

        using var client = corsFactory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Options, "/mcp");
        request.Headers.Add("Origin", "https://evil.example.com");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        // Act
        var response = await client.SendAsync(request);

        // Assert
        response.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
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

}