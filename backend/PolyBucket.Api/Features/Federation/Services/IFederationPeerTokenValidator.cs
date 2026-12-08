using PolyBucket.Database.Entities.Federation;

namespace PolyBucket.Api.Features.Federation.Services;

public interface IFederationPeerTokenValidator
{
    Task<FederatedInstance?> ValidateAuthorizationHeaderAsync(
        string? authorizationHeader,
        CancellationToken cancellationToken = default);
}
