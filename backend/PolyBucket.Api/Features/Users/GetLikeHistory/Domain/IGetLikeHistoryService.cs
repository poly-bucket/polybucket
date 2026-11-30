using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Users.GetLikeHistory.Domain;

public interface IGetLikeHistoryService
{
    Task<(GetLikeHistoryOutcome Outcome, GetLikeHistoryResult? Result)> GetHistoryAsync(
        GetLikeHistoryQuery query,
        CancellationToken cancellationToken = default);
}
