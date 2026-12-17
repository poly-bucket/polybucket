namespace PolyBucket.Api.Features.Federation.Services;

public sealed class FederationOutboundUrlValidationHandler(FederationRemoteUrlPolicy urlPolicy) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri != null && !urlPolicy.IsAllowed(request.RequestUri))
        {
            throw new InvalidOperationException("Federation outbound URL is not allowed.");
        }

        return base.SendAsync(request, cancellationToken);
    }
}