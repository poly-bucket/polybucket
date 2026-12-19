namespace PolyBucket.Api.Features.Mcp.Auditing;

public interface IMcpUsageRecorder
{
    Task RecordToolCallAsync(McpToolAuditRecord record, CancellationToken cancellationToken = default);
}

public sealed record McpToolAuditRecord(
    Guid ApiKeyId,
    string ToolName,
    int ResponseCode,
    long ResponseTimeMs,
    string? UserAgent,
    string? IpAddress);