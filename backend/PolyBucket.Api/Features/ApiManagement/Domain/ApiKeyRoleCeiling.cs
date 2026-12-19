namespace PolyBucket.Api.Features.ApiManagement.Domain;

public sealed class ApiKeyRoleCeiling
{
    public ApiKeyAuthLevel MaxAuthLevel { get; set; } = ApiKeyAuthLevel.Read;
    public string[] Scopes { get; set; } = Array.Empty<string>();
}