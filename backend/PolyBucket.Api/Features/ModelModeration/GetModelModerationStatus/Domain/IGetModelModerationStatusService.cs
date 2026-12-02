using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Domain;

public interface IGetModelModerationStatusService
{
    Task<GetModelModerationStatusResult> GetAsync(Guid modelId, Guid callerId, CancellationToken cancellationToken = default);
}
