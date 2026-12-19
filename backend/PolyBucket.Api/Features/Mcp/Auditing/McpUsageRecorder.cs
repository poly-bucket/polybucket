using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.ApiManagement;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Mcp.Auditing;

public class McpUsageRecorder(PolyBucketDbContext context) : IMcpUsageRecorder
{
    public async Task RecordToolCallAsync(McpToolAuditRecord record, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        context.ApiKeyUsages.Add(new ApiKeyUsage
        {
            Id = Guid.NewGuid(),
            ApiKeyId = record.ApiKeyId,
            Endpoint = $"mcp/{record.ToolName}",
            Method = "MCP_TOOL",
            ResponseCode = record.ResponseCode,
            ResponseTimeMs = record.ResponseTimeMs,
            UserAgent = record.UserAgent,
            IpAddress = record.IpAddress,
            RequestedAt = now,
            CreatedAt = now,
            CreatedById = Guid.Empty,
            UpdatedById = Guid.Empty,
            UpdatedAt = now
        });

        await context.ApiKeys
            .Where(k => k.Id == record.ApiKeyId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(k => k.LastUsedAt, now)
                    .SetProperty(k => k.TotalRequests, k => k.TotalRequests + 1)
                    .SetProperty(k => k.UpdatedAt, now),
                cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
    }
}