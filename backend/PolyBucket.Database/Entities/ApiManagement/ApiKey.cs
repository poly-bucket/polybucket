using PolyBucket.Database.Common;

namespace PolyBucket.Database.Entities.ApiManagement;

public class ApiKey : Auditable
{
    public string Name { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string SecretHash { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? ExpiresAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public string? Description { get; set; }
    public string[] Scopes { get; set; } = Array.Empty<string>();
    public string[] Permissions { get; set; } = Array.Empty<string>();
    public int RateLimitPerHour { get; set; } = 1000;
    public int RateLimitPerDay { get; set; } = 10000;
    public long TotalRequests { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokeReason { get; set; }
}