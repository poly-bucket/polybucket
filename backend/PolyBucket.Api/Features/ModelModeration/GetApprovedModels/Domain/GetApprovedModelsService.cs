using PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Repository;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Domain;

public class GetApprovedModelsService(IGetApprovedModelsRepository repository) : IGetApprovedModelsService
{
    private readonly IGetApprovedModelsRepository _repository = repository;

    public Task<ApprovedModelsResponse> GetAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return _repository.GetApprovedAsync(page, pageSize, cancellationToken);
    }
}
