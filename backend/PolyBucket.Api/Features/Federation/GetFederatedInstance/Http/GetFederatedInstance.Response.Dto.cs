namespace PolyBucket.Api.Features.Federation.GetFederatedInstance.Http;

public class FederatedInstanceDetailDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; }
    public string SyncMode { get; set; } = string.Empty;
    public string? SyncInterval { get; set; }
    public bool AutoImportNewModels { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public DateTime? NextSyncAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
