using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace PolyBucket.Api.Features.Federation.Services;

public sealed class FederationPrivatePeerUrlsStartupWarning(
    FederationRemoteUrlPolicy urlPolicy,
    ILogger<FederationPrivatePeerUrlsStartupWarning> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (urlPolicy.AllowPrivateHosts)
        {
            logger.LogWarning(
                "Federation:AllowPrivatePeerUrls is enabled. Federation accepts peer URLs that target loopback and private network addresses. Peer URLs must still use HTTPS. Use this only for local development or a private network you control.");
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}