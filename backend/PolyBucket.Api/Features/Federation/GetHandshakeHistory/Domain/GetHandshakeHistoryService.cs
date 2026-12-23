using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Http;
using PolyBucket.Api.Features.Federation.GetHandshakeHistory.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;

namespace PolyBucket.Api.Features.Federation.GetHandshakeHistory.Domain;

public class GetHandshakeHistoryService(
    IGetHandshakeHistoryRepository repository,
    IFederationInstanceIdentity instanceIdentity) : IGetHandshakeHistoryService
{
    public async Task<IReadOnlyList<FederationHandshakeHistoryItemDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var identity = await instanceIdentity.GetSnapshotAsync(cancellationToken);
        var localBase = identity.BaseUrl.TrimEnd('/');
        var handshakes = await repository.GetAllAsync(cancellationToken);

        var instancesByUrl = await ResolveInstancesByUrlAsync(handshakes, cancellationToken);

        return handshakes
            .Select(h => MapHandshake(h, localBase, instancesByUrl))
            .ToList();
    }

    private static FederationHandshakeHistoryItemDto MapHandshake(
        FederationHandshake handshake,
        string localBase,
        IReadOnlyDictionary<string, FederatedInstance> instancesByUrl)
    {
        var initiatorUrl = handshake.InitiatorUrl.TrimEnd('/');
        var responderUrl = handshake.ResponderUrl.TrimEnd('/');
        var isOutbound = string.Equals(initiatorUrl, localBase, StringComparison.OrdinalIgnoreCase);
        var direction = isOutbound ? "Outbound" : "Inbound";
        var peerUrl = isOutbound ? responderUrl : initiatorUrl;

        var peerInstance = isOutbound ? handshake.ResponderInstance : handshake.InitiatorInstance;
        var peerName = peerInstance?.Name
            ?? instancesByUrl.GetValueOrDefault(peerUrl)?.Name
            ?? peerUrl;

        return new FederationHandshakeHistoryItemDto
        {
            Id = handshake.Id,
            PeerUrl = peerUrl,
            PeerName = peerName,
            InitiatorUrl = initiatorUrl,
            ResponderUrl = responderUrl,
            Direction = direction,
            Status = handshake.Status.ToString(),
            ErrorMessage = handshake.ErrorMessage,
            CreatedAt = handshake.CreatedAt,
            UpdatedAt = handshake.UpdatedAt,
            CompletedAt = handshake.CompletedAt,
            ExpiresAt = handshake.ExpiresAt
        };
    }

    private static Task<IReadOnlyDictionary<string, FederatedInstance>> ResolveInstancesByUrlAsync(
        IReadOnlyList<FederationHandshake> handshakes,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        var map = new Dictionary<string, FederatedInstance>(StringComparer.OrdinalIgnoreCase);

        foreach (var handshake in handshakes)
        {
            if (handshake.InitiatorInstance != null)
            {
                map.TryAdd(handshake.InitiatorUrl.TrimEnd('/'), handshake.InitiatorInstance);
            }

            if (handshake.ResponderInstance != null)
            {
                map.TryAdd(handshake.ResponderUrl.TrimEnd('/'), handshake.ResponderInstance);
            }
        }

        return Task.FromResult<IReadOnlyDictionary<string, FederatedInstance>>(map);
    }
}