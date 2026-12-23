using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Federation.PreviewFederationPeer.Http;
using PolyBucket.Api.Features.Federation.Services;

namespace PolyBucket.Api.Features.Federation.PreviewFederationPeer.Domain;

public interface IPreviewFederationPeerService
{
    Task<ActionResult<PreviewFederationPeerResponse>> PreviewAsync(
        PreviewFederationPeerRequest request,
        CancellationToken cancellationToken = default);
}

public class PreviewFederationPeerService(
    IFederationWellKnownClient wellKnownClient,
    FederationRemoteUrlPolicy urlPolicy) : IPreviewFederationPeerService
{
    public async Task<ActionResult<PreviewFederationPeerResponse>> PreviewAsync(
        PreviewFederationPeerRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RemoteUrl))
        {
            return new BadRequestObjectResult("Remote URL is required");
        }

        if (!Uri.TryCreate(request.RemoteUrl.Trim(), UriKind.Absolute, out var remoteUri) ||
            remoteUri.Scheme != Uri.UriSchemeHttps)
        {
            return new BadRequestObjectResult("Remote URL must be a valid HTTPS URL");
        }

        if (!urlPolicy.IsAllowed(remoteUri))
        {
            return new BadRequestObjectResult("Remote URL is not allowed");
        }

        var remoteBase = request.RemoteUrl.Trim().TrimEnd('/');
        var wellKnown = await wellKnownClient.FetchAsync(remoteBase, cancellationToken);
        if (!wellKnown.IsValid)
        {
            var detail = string.IsNullOrWhiteSpace(wellKnown.ErrorMessage)
                ? "Could not verify remote instance as a valid PolyBucket instance"
                : $"Could not verify remote instance as a valid PolyBucket instance ({wellKnown.ErrorMessage})";
            return new UnprocessableEntityObjectResult(detail);
        }

        return new OkObjectResult(new PreviewFederationPeerResponse
        {
            RemoteUrl = remoteBase,
            InstanceName = wellKnown.InstanceName,
            Software = wellKnown.Software,
            FederationEnabled = wellKnown.FederationEnabled
        });
    }
}