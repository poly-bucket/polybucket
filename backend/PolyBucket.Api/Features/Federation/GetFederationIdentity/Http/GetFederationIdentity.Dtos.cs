namespace PolyBucket.Api.Features.Federation.GetFederationIdentity.Http;

public class FederationIdentityResponse
{
    public string Software { get; set; } = "PolyBucket";

    public Guid InstanceId { get; set; }

    public string InstanceName { get; set; } = string.Empty;

    public bool FederationEnabled { get; set; }
}