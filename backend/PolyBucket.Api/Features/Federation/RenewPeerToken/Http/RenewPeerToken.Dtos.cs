namespace PolyBucket.Api.Features.Federation.RenewPeerToken.Http;

public class RenewPeerTokenRequest
{
    public string Token { get; set; } = string.Empty;
    public DateTime? TokenExpiry { get; set; }
}

public class RenewPeerTokenResponse
{
    public string Status { get; set; } = "accepted";
}