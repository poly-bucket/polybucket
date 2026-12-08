using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Http;
using PolyBucket.Database.Entities.Federation;

namespace PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Repository;

public class GetStagedFederatedModelsRepository(PolyBucketDbContext context) : IGetStagedFederatedModelsRepository
{
    public Task<bool> InstanceExistsAsync(Guid instanceId, CancellationToken cancellationToken = default) =>
        context.FederatedInstances.AnyAsync(i => i.Id == instanceId, cancellationToken);

    public Task<List<StagedFederatedModelDto>> GetByInstanceAsync(Guid instanceId, CancellationToken cancellationToken = default)
    {
        return context.FederatedModels
            .AsNoTracking()
            .Where(m => m.FederatedInstanceId == instanceId && m.Direction == FederationDirection.Incoming)
            .OrderByDescending(m => m.RemoteUpdatedAt)
            .Select(m => new StagedFederatedModelDto
            {
                Id = m.Id,
                FederatedInstanceId = m.FederatedInstanceId,
                RemoteModelId = m.RemoteModelId,
                LocalModelId = m.LocalModelId,
                RemoteModelName = m.RemoteModelName,
                RemoteModelDescription = m.RemoteModelDescription,
                RemoteAuthorName = m.RemoteAuthorName,
                RemoteLicense = m.RemoteLicense,
                RemoteFileSize = m.RemoteFileSize,
                SyncStatus = m.SyncStatus.ToString(),
                SyncError = m.SyncError,
                IsVisible = m.IsVisible,
                HasLocalCache = m.HasLocalCache,
                LastSyncAt = m.LastSyncAt,
                RemoteUpdatedAt = m.RemoteUpdatedAt
            })
            .ToListAsync(cancellationToken);
    }
}
