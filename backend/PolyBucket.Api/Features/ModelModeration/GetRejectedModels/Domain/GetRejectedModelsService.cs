using PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Repository;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Domain;

public class GetRejectedModelsService(IGetRejectedModelsRepository repository) : IGetRejectedModelsService
{
    private readonly IGetRejectedModelsRepository _repository = repository;

    public Task<RejectedModelsResponse> GetAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return _repository.GetRejectedAsync(page, pageSize, cancellationToken);
    }
}
