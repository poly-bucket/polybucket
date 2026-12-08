namespace PolyBucket.Api.Features.Federation.StartHandshake.Http;

public class StartHandshakeRequest
{
    /// <summary>
    /// Public site URL of the remote instance
    /// </summary>
    public string RemoteUrl { get; set; } = string.Empty;

    /// <summary>
    /// Optional display name for the remote instance
    /// </summary>
    public string? RemoteName { get; set; }

    /// <summary>
    /// Invite code issued by the remote instance
    /// </summary>
    public string RemoteInviteCode { get; set; } = string.Empty;
}

public class StartHandshakeResponse
{
    public Guid InstanceId { get; set; }

    public string RemoteUrl { get; set; } = string.Empty;

    public string RemoteName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? Message { get; set; }
}