using PolyBucket.Database.Common;

namespace PolyBucket.Database.Entities.ApiManagement;

public class ApiKeyUsage : Auditable
{
    public Guid ApiKeyId { get; set; }
    public string Endpoint { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public int ResponseCode { get; set; }
    public long ResponseTimeMs { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }
    public DateTime RequestedAt { get; set; }
}