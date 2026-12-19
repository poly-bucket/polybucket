namespace PolyBucket.Api.Features.ApiManagement.CreateApiKey.Http;

public class CreateApiKeyResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Secret { get; set; } = string.Empty;
    public string BearerToken { get; set; } = string.Empty;
    public string[] Scopes { get; set; } = Array.Empty<string>();
    public string[] Permissions { get; set; } = Array.Empty<string>();
    public DateTime? ExpiresAt { get; set; }
    public int RateLimitPerHour { get; set; }
    public int RateLimitPerDay { get; set; }
    public DateTime CreatedAt { get; set; }
}