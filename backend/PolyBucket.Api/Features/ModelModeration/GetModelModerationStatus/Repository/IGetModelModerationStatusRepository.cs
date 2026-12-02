using PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Domain;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Repository;

public interface IGetModelModerationStatusRepository
{
    Task<Guid?> GetAuthorIdAsync(Guid modelId, CancellationToken cancellationToken = default);

    Task<ModelModerationStatusSnapshot?> GetSnapshotAsync(Guid modelId, CancellationToken cancellationToken = default);
}
