using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Http;

namespace PolyBucket.Api.Features.Federation.GetHandshakeHistory.Domain;

public interface IGetHandshakeHistoryService
{
    Task<IReadOnlyList<FederationHandshakeHistoryItemDto>> GetAllAsync(CancellationToken cancellationToken = default);
}