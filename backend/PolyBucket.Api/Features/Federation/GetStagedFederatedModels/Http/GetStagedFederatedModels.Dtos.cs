namespace PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Http;

public class StagedFederatedModelDto
{
    public Guid Id { get; set; }
    public Guid FederatedInstanceId { get; set; }
    public Guid? RemoteModelId { get; set; }
    public Guid? LocalModelId { get; set; }
    public string RemoteModelName { get; set; } = string.Empty;
    public string RemoteModelDescription { get; set; } = string.Empty;
    public string? RemoteAuthorName { get; set; }
    public string? RemoteLicense { get; set; }
    public long RemoteFileSize { get; set; }
    public string SyncStatus { get; set; } = string.Empty;
    public string? SyncError { get; set; }
    public bool IsVisible { get; set; }
    public bool HasLocalCache { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public DateTime RemoteUpdatedAt { get; set; }
}
