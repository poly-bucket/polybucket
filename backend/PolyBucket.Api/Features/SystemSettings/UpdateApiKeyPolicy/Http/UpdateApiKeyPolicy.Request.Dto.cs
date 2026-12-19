using System.ComponentModel.DataAnnotations;
using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.SystemSettings.UpdateApiKeyPolicy.Http;

public sealed class UpdateApiKeyPolicyRequestDto
{
    [Required]
    public ApiKeyCreationAudience CreationAudience { get; set; }

    [Required]
    public Dictionary<string, ApiKeyRoleCeilingDto> Ceilings { get; set; } = new();
}

public sealed class ApiKeyRoleCeilingDto
{
    [Required]
    public ApiKeyAuthLevel MaxAuthLevel { get; set; }

    [Required]
    public string[] Scopes { get; set; } = Array.Empty<string>();
}