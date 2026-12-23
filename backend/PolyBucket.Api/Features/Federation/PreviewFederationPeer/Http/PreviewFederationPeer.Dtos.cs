namespace PolyBucket.Api.Features.Federation.PreviewFederationPeer.Http;

public class PreviewFederationPeerRequest
{
    public string RemoteUrl { get; set; } = string.Empty;
}

public class PreviewFederationPeerResponse
{
    public string RemoteUrl { get; set; } = string.Empty;

    public string InstanceName { get; set; } = string.Empty;

    public string Software { get; set; } = string.Empty;

    public bool FederationEnabled { get; set; }
}