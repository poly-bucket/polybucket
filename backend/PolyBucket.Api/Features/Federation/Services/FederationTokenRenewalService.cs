using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PolyBucket.Api.Features.Federation.RenewPeerToken.Http;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.Services;

public interface IFederationTokenRenewalService
{
    Task<int> RenewDueTokensAsync(CancellationToken cancellationToken = default);
}

public class FederationTokenRenewalService(
    PolyBucketDbContext context,
    IFederationTokenService tokenService,
    IFederationInstanceIdentity instanceIdentity,
    IHttpClientFactory httpClientFactory,
    ILogger<FederationTokenRenewalService> logger) : IFederationTokenRenewalService
{
    private static readonly TimeSpan RenewalMargin = TimeSpan.FromDays(1);

    public async Task<int> RenewDueTokensAsync(CancellationToken cancellationToken = default)
    {
        var identity = await instanceIdentity.GetSnapshotAsync(cancellationToken);
        var renewBefore = DateTime.UtcNow.Add(RenewalMargin);

        var duePeers = await context.FederatedInstances
            .Where(i => i.IsEnabled
                && i.Status == FederationStatus.Active
                && i.TokenRenewalMode == TokenRenewalMode.Automatic
                && i.OurTokenExpiry != null
                && i.OurTokenExpiry <= renewBefore
                && !string.IsNullOrWhiteSpace(i.TheirToken))
            .ToListAsync(cancellationToken);

        if (duePeers.Count == 0)
        {
            return 0;
        }

        var httpClient = httpClientFactory.CreateClient(FederationWellKnownClient.HttpClientName);
        var renewedCount = 0;

        foreach (var peer in duePeers)
        {
            try
            {
                var newToken = await tokenService.GenerateTokenAsync(peer.Id, peer.Id, identity.BaseUrl, 90);
                var newExpiry = DateTime.UtcNow.AddDays(90);
                var plainPeerToken = await tokenService.DecryptTokenAsync(peer.TheirToken!);
                var remoteBase = peer.BaseUrl.TrimEnd('/');

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{remoteBase}/federation/token/renew");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", plainPeerToken);
                request.Content = JsonContent.Create(new RenewPeerTokenRequest
                {
                    Token = newToken,
                    TokenExpiry = newExpiry
                });

                using var response = await httpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning(
                        "Federation token renewal delivery failed for peer {PeerId}: HTTP {StatusCode}",
                        peer.Id,
                        (int)response.StatusCode);
                    continue;
                }

                peer.OurToken = await tokenService.EncryptTokenAsync(newToken);
                peer.OurTokenExpiry = newExpiry;
                peer.UpdatedAt = DateTime.UtcNow;
                await context.SaveChangesAsync(cancellationToken);
                renewedCount++;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Federation token renewal failed for peer {PeerId}", peer.Id);
            }
        }

        return renewedCount;
    }
}