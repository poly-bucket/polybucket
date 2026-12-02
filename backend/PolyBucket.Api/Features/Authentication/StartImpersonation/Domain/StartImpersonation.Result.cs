namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;

public enum StartImpersonationStatus
{
    Success,
    Disabled,
    Invalid,
    Forbidden,
    NotFound
}

public sealed class StartImpersonationResult
{
    public StartImpersonationStatus Status { get; init; }
    public string? Message { get; init; }
    public StartImpersonationResponse? Session { get; init; }

    public static StartImpersonationResult Success(StartImpersonationResponse session) =>
        new() { Status = StartImpersonationStatus.Success, Session = session };

    public static StartImpersonationResult Fail(StartImpersonationStatus status, string message) =>
        new() { Status = status, Message = message };
}

public sealed class StartImpersonationResponse
{
    public required string AccessToken { get; init; }
    public required DateTime AccessTokenExpiresAt { get; init; }
    public required Guid UserId { get; init; }
    public required string Email { get; init; }
    public required string Username { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
    public required Guid ImpersonatorUserId { get; init; }
    public required string ImpersonatorUsername { get; init; }
}
