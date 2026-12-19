using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.ApiManagement.GetApiKeyOptions.Http;

public sealed class GetApiKeyOptionsResponseDto
{
    public bool CanCreate { get; set; }
    public ApiKeyAuthLevel MaxAuthLevel { get; set; }
    public List<ApiKeyScopeOptionDto> Scopes { get; set; } = [];
}

public sealed class ApiKeyScopeOptionDto
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public ApiKeyAuthLevel AuthLevel { get; set; }
    public string[] McpTools { get; set; } = Array.Empty<string>();
}