using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.Mcp.Middleware;
using PolyBucket.Api.Settings;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Mcp.Middleware;

public class McpHostValidationMiddlewareTests
{
    private static McpHostValidationMiddleware CreateMiddleware(McpSettings settings)
    {
        return new McpHostValidationMiddleware(
            _ => Task.CompletedTask,
            Options.Create(settings));
    }

    [Fact(DisplayName = "When the allowlist is empty, the middleware passes through.")]
    public async Task InvokeAsync_EmptyAllowlist_PassesThrough()
    {
        // Arrange
        var settings = new McpSettings
        {
            Enabled = true,
            EndpointPath = "/mcp",
            NormalizedAllowedHosts = []
        };
        var middleware = CreateMiddleware(settings);
        var context = new DefaultHttpContext();
        context.Request.Path = "/mcp";
        context.Request.Host = new HostString("evil.example.com");

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Fact(DisplayName = "When the host is allowed, the middleware calls next.")]
    public async Task InvokeAsync_AllowedHost_CallsNext()
    {
        // Arrange
        var settings = new McpSettings
        {
            Enabled = true,
            EndpointPath = "/mcp",
            NormalizedAllowedHosts = ["models.example.com"]
        };
        var middleware = new McpHostValidationMiddleware(
            _ =>
            {
                return Task.CompletedTask;
            },
            Options.Create(settings));
        var context = new DefaultHttpContext();
        context.Request.Path = "/mcp";
        context.Request.Host = new HostString("models.example.com");

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
    }

    [Fact(DisplayName = "When the host is denied, the middleware returns 400.")]
    public async Task InvokeAsync_DeniedHost_Returns400()
    {
        // Arrange
        var settings = new McpSettings
        {
            Enabled = true,
            EndpointPath = "/mcp",
            NormalizedAllowedHosts = ["models.example.com"]
        };
        var middleware = CreateMiddleware(settings);
        var context = new DefaultHttpContext();
        context.Request.Path = "/mcp";
        context.Request.Host = new HostString("evil.example.com");

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
    }
}