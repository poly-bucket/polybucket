using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Domain;

public interface IGetApprovedModelsService
{
    Task<ApprovedModelsResponse> GetAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}
