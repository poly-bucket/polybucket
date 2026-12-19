namespace PolyBucket.Api.Features.ApiManagement.Domain;

public sealed class ApiKeyPolicyDocument
{
    public ApiKeyCreationAudience CreationAudience { get; set; } = ApiKeyCreationAudience.AllUsers;
    public Dictionary<string, ApiKeyRoleCeiling> Ceilings { get; set; } = new(StringComparer.Ordinal);
}