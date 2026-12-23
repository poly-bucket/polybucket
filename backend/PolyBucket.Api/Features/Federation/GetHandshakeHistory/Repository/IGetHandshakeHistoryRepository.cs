using PolyBucket.Database.Entities.Federation;

namespace PolyBucket.Api.Features.Federation.GetHandshakeHistory.Repository;

public interface IGetHandshakeHistoryRepository
{
    Task<IReadOnlyList<FederationHandshake>> GetAllAsync(CancellationToken cancellationToken = default);
}