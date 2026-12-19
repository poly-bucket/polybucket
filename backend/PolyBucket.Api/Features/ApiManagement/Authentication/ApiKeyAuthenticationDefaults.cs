namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public static class ApiKeyAuthenticationDefaults
{
    public const string AuthenticationScheme = "ApiKey";
    public const string PermissionClaimType = "api_key_permission";
    public const string ApiKeyIdClaimType = "api_key_id";
    public const string RateLimitPerHourClaimType = "api_key_rate_hour";
    public const string RateLimitPerDayClaimType = "api_key_rate_day";
}