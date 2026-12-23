namespace PolyBucket.Api.Features.Federation.GetHandshakeHistory.Http;

public class FederationHandshakeHistoryItemDto
{
    public Guid Id { get; set; }

    public string PeerUrl { get; set; } = string.Empty;

    public string PeerName { get; set; } = string.Empty;

    public string InitiatorUrl { get; set; } = string.Empty;

    public string ResponderUrl { get; set; } = string.Empty;

    public string Direction { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime ExpiresAt { get; set; }
}