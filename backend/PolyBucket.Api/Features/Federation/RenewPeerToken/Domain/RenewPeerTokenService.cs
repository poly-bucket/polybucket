using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.RenewPeerToken.Http;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.RenewPeerToken.Domain;

public interface IRenewPeerTokenService
{
    Task<ActionResult<RenewPeerTokenResponse>> RenewAsync(
        RenewPeerTokenRequest request,
        string? authorizationHeader,
        CancellationToken cancellationToken = default);
}

public class RenewPeerTokenService(
    PolyBucketDbContext context,
    IFederationPeerTokenValidator peerTokenValidator,
    IFederationTokenService tokenService) : IRenewPeerTokenService
{
    public async Task<ActionResult<RenewPeerTokenResponse>> RenewAsync(
        RenewPeerTokenRequest request,
        string? authorizationHeader,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
        {
            return new BadRequestObjectResult("Token is required");
        }

        var peer = await peerTokenValidator.ValidateAuthorizationHeaderAsync(authorizationHeader, cancellationToken);
        if (peer == null)
        {
            return new UnauthorizedObjectResult("Valid federation token required");
        }

        var expiry = request.TokenExpiry ?? await tokenService.GetTokenExpirationAsync(request.Token);
        if (expiry == null)
        {
            return new BadRequestObjectResult("Provided token is invalid");
        }

        var instance = await context.FederatedInstances.FindAsync([peer.Id], cancellationToken);
        if (instance == null)
        {
            return new NotFoundObjectResult("Federated instance not found");
        }

        instance.TheirToken = await tokenService.EncryptTokenAsync(request.Token);
        instance.TheirTokenExpiry = expiry;
        instance.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        return new OkObjectResult(new RenewPeerTokenResponse());
    }
}