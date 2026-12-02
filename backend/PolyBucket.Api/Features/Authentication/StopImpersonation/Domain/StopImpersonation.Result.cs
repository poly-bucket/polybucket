namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;

public enum StopImpersonationStatus
{
    Success,
    Forbidden,
    NotFound
}

public sealed class StopImpersonationResult
{
    public StopImpersonationStatus Status { get; init; }
    public string? Message { get; init; }
    public StopImpersonationResponse? Session { get; init; }

    public static StopImpersonationResult Success(StopImpersonationResponse session) =>
        new() { Status = StopImpersonationStatus.Success, Session = session };

    public static StopImpersonationResult Fail(StopImpersonationStatus status, string message) =>
        new() { Status = status, Message = message };
}

public sealed class StopImpersonationResponse
{
    public required string AccessToken { get; init; }
    public required DateTime AccessTokenExpiresAt { get; init; }
    public required Guid UserId { get; init; }
    public required string Email { get; init; }
    public required string Username { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
}
