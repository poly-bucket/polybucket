using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Users.GetFollowingHistory.Domain;

public interface IGetFollowingHistoryService
{
    Task<(GetFollowingHistoryOutcome Outcome, GetFollowingHistoryResult? Result)> GetHistoryAsync(
        GetFollowingHistoryQuery query,
        CancellationToken cancellationToken = default);
}
