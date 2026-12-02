using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Domain;

public interface IGetRejectedModelsService
{
    Task<RejectedModelsResponse> GetAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}
