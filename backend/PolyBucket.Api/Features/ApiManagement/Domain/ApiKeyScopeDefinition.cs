namespace PolyBucket.Api.Features.ApiManagement.Domain;

public sealed record ApiKeyScopeDefinition(
    string Id,
    string Label,
    ApiKeyAuthLevel AuthLevel,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> McpTools);