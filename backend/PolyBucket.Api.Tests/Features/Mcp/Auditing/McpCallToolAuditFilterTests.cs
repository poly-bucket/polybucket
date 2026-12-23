using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Moq;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Features.Mcp.Auditing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp.Auditing;

public class McpCallToolAuditFilterTests
{
    [Fact(DisplayName = "When the tool call is canceled, the audit filter records 499.")]
    public async Task Filter_Canceled_Records499()
    {
        // Arrange
        var apiKeyId = Guid.NewGuid();
        var recorder = new Mock<IMcpUsageRecorder>();
        McpToolAuditRecord? captured = null;
        recorder
            .Setup(r => r.RecordToolCallAsync(It.IsAny<McpToolAuditRecord>(), It.IsAny<CancellationToken>()))
            .Callback<McpToolAuditRecord, CancellationToken>((record, _) => captured = record)
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddSingleton(recorder.Object);
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor
        {
            HttpContext = BuildHttpContext(apiKeyId)
        });
        var provider = services.BuildServiceProvider();
        var request = CreateRequestContext(provider);
        var filter = McpCallToolAuditFilter.Create();
        var handler = filter((_, _) =>
            ValueTask.FromException<CallToolResult>(new OperationCanceledException()));

        // Act
        await Should.ThrowAsync<OperationCanceledException>(async () =>
            await handler(request, CancellationToken.None));

        // Assert
        captured.ShouldNotBeNull();
        captured!.ResponseCode.ShouldBe(499);
    }

    [Fact(DisplayName = "When the tool call throws, the audit filter records 500.")]
    public async Task Filter_Exception_Records500()
    {
        // Arrange
        var apiKeyId = Guid.NewGuid();
        var recorder = new Mock<IMcpUsageRecorder>();
        McpToolAuditRecord? captured = null;
        recorder
            .Setup(r => r.RecordToolCallAsync(It.IsAny<McpToolAuditRecord>(), It.IsAny<CancellationToken>()))
            .Callback<McpToolAuditRecord, CancellationToken>((record, _) => captured = record)
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddSingleton(recorder.Object);
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor
        {
            HttpContext = BuildHttpContext(apiKeyId)
        });
        var provider = services.BuildServiceProvider();
        var request = CreateRequestContext(provider);
        var filter = McpCallToolAuditFilter.Create();
        var handler = filter((_, _) =>
            ValueTask.FromException<CallToolResult>(new InvalidOperationException("boom")));

        // Act
        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await handler(request, CancellationToken.None));

        // Assert
        captured.ShouldNotBeNull();
        captured!.ResponseCode.ShouldBe(500);
    }

    private static HttpContext BuildHttpContext(Guid apiKeyId)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ApiKeyAuthenticationDefaults.ApiKeyIdClaimType, apiKeyId.ToString())
        ],
        ApiKeyAuthenticationDefaults.AuthenticationScheme);

        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity)
        };
        return context;
    }

    private static RequestContext<CallToolRequestParams> CreateRequestContext(IServiceProvider services)
    {
        var requestType = typeof(RequestContext<>).MakeGenericType(typeof(CallToolRequestParams));
        var request = Activator.CreateInstance(requestType)
            ?? throw new InvalidOperationException("Failed to create MCP request context.");

        var servicesProperty = requestType.GetProperty(
            nameof(RequestContext<CallToolRequestParams>.Services),
            BindingFlags.Public | BindingFlags.Instance);
        servicesProperty?.SetValue(request, services);

        var paramsProperty = requestType.GetProperty(
            nameof(RequestContext<CallToolRequestParams>.Params),
            BindingFlags.Public | BindingFlags.Instance);
        paramsProperty?.SetValue(request, new CallToolRequestParams { Name = "search_models" });

        return (RequestContext<CallToolRequestParams>)request;
    }
}