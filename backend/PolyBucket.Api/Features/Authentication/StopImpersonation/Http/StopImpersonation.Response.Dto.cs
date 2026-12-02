namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Http;

public class StopImpersonationResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    public StopImpersonationUserDto User { get; set; } = new();
}

public class StopImpersonationUserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; set; } = [];
}
