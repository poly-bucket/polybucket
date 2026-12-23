using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using PolyBucket.Api.Features.ApiManagement.Authentication;

namespace PolyBucket.Api.Features.Mcp.Auditing;

public static class McpCallToolAuditFilter
{
    public static McpRequestFilter<CallToolRequestParams, CallToolResult> Create() =>
        next => async (request, cancellationToken) =>
        {
            var stopwatch = Stopwatch.StartNew();
            try
            {
                var result = await next(request, cancellationToken);
                stopwatch.Stop();
                await TryRecordAsync(request, 200, stopwatch.ElapsedMilliseconds, cancellationToken);
                return result;
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();
                await TryRecordAsync(request, 499, stopwatch.ElapsedMilliseconds, CancellationToken.None);
                throw;
            }
            catch
            {
                stopwatch.Stop();
                await TryRecordAsync(request, 500, stopwatch.ElapsedMilliseconds, CancellationToken.None);
                throw;
            }
        };

    private static async Task TryRecordAsync(
        RequestContext<CallToolRequestParams> request,
        int responseCode,
        long elapsedMs,
        CancellationToken cancellationToken)
    {
        var services = request.Services;
        if (services == null)
        {
            return;
        }

        var httpContextAccessor = services.GetService<IHttpContextAccessor>();
        var httpContext = httpContextAccessor?.HttpContext;
        var principal = httpContext?.User;
        var apiKeyIdText = principal?.FindFirst(ApiKeyAuthenticationDefaults.ApiKeyIdClaimType)?.Value;
        if (!Guid.TryParse(apiKeyIdText, out var apiKeyId))
        {
            return;
        }

        var recorder = services.GetService<IMcpUsageRecorder>();
        if (recorder == null)
        {
            return;
        }

        await recorder.RecordToolCallAsync(
            new McpToolAuditRecord(
                apiKeyId,
                request.Params?.Name ?? "unknown",
                responseCode,
                elapsedMs,
                httpContext?.Request.Headers.UserAgent.ToString(),
                httpContext?.Connection.RemoteIpAddress?.ToString()),
            cancellationToken);
    }
}