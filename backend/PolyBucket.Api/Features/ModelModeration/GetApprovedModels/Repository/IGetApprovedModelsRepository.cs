using PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Domain;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Repository;

public interface IGetApprovedModelsRepository
{
    Task<ApprovedModelsResponse> GetApprovedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}
