using PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Http;

namespace PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Repository;

public interface IGetStagedFederatedModelsRepository
{
    Task<bool> InstanceExistsAsync(Guid instanceId, CancellationToken cancellationToken = default);
    Task<List<StagedFederatedModelDto>> GetByInstanceAsync(Guid instanceId, CancellationToken cancellationToken = default);
}
