namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public static class ApiKeyRequestCredentialResolver
{
    public static bool HasApiKeyCredential(HttpRequest request)
    {
        if (request.Headers.TryGetValue("X-API-Key", out var apiKeyHeader))
        {
            if (!string.IsNullOrWhiteSpace(apiKeyHeader.FirstOrDefault()))
            {
                return true;
            }
        }

        if (!request.Headers.TryGetValue("Authorization", out var authorizationHeader))
        {
            return false;
        }

        var authorization = authorizationHeader.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authorization))
        {
            return false;
        }

        var token = authorization.Trim();
        if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            token = token[7..].Trim();
        }

        return token.StartsWith("pb_", StringComparison.Ordinal);
    }
}