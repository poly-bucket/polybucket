using static BCrypt.Net.BCrypt;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.ApiManagement;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public class ApiKeyValidator(PolyBucketDbContext context) : IApiKeyValidator
{
    public async Task<ApiKey?> ValidateAsync(string publicKey, string secret, CancellationToken cancellationToken = default)
    {
        var apiKey = await context.ApiKeys
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Key == publicKey, cancellationToken);

        if (apiKey == null || !apiKey.IsActive || apiKey.RevokedAt.HasValue)
        {
            return null;
        }

        if (apiKey.ExpiresAt.HasValue && apiKey.ExpiresAt.Value <= DateTime.UtcNow)
        {
            return null;
        }

        if (!Verify(secret, apiKey.SecretHash))
        {
            return null;
        }

        return apiKey;
    }
}