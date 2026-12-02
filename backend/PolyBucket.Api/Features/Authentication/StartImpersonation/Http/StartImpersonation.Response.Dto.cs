namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Http;

public class StartImpersonationResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    public StartImpersonationUserDto User { get; set; } = new();
}

public class StartImpersonationUserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; set; } = [];
    public Guid ImpersonatorUserId { get; set; }
    public string ImpersonatorUsername { get; set; } = string.Empty;
}
