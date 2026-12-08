using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Http;
using PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Repository;

namespace PolyBucket.Api.Features.Federation.GetStagedFederatedModels.Domain;

public interface IGetStagedFederatedModelsService
{
    Task<ActionResult<List<StagedFederatedModelDto>>> GetByInstanceAsync(Guid instanceId, CancellationToken cancellationToken = default);
}

public class GetStagedFederatedModelsService(IGetStagedFederatedModelsRepository repository) : IGetStagedFederatedModelsService
{
    public async Task<ActionResult<List<StagedFederatedModelDto>>> GetByInstanceAsync(Guid instanceId, CancellationToken cancellationToken = default)
    {
        var exists = await repository.InstanceExistsAsync(instanceId, cancellationToken);
        if (!exists)
        {
            return new NotFoundObjectResult($"Federated instance with ID {instanceId} not found");
        }

        var items = await repository.GetByInstanceAsync(instanceId, cancellationToken);
        return new OkObjectResult(items);
    }
}
