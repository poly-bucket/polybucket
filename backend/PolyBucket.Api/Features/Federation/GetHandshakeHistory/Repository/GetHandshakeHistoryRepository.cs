using PolyBucket.Api.Features.Federation.Repository;
using PolyBucket.Database.Entities.Federation;

namespace PolyBucket.Api.Features.Federation.GetHandshakeHistory.Repository;

public class GetHandshakeHistoryRepository(IFederationRepository federationRepository) : IGetHandshakeHistoryRepository
{
    public async Task<IReadOnlyList<FederationHandshake>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        var items = await federationRepository.GetAllHandshakesAsync();
        return items.ToList();
    }
}