using PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Domain;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetRejectedModels.Repository;

public interface IGetRejectedModelsRepository
{
    Task<RejectedModelsResponse> GetRejectedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}
