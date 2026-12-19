using System.ComponentModel.DataAnnotations;

namespace PolyBucket.Api.Features.ApiManagement.CreateApiKey.Http;

public class CreateApiKeyRequestDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required]
    [MinLength(1)]
    public string[] Scopes { get; set; } = Array.Empty<string>();

    public DateTime? ExpiresAt { get; set; }

    public int? RateLimitPerHour { get; set; }

    public int? RateLimitPerDay { get; set; }
}