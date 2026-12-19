using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.SystemSettings.GetApiKeyPolicy.Http;

public sealed class ApiKeyPolicyResponseDto
{
    public ApiKeyCreationAudience CreationAudience { get; set; }
    public Dictionary<string, ApiKeyRoleCeilingDto> Ceilings { get; set; } = new();
}

public sealed class ApiKeyRoleCeilingDto
{
    public ApiKeyAuthLevel MaxAuthLevel { get; set; }
    public string[] Scopes { get; set; } = Array.Empty<string>();
}