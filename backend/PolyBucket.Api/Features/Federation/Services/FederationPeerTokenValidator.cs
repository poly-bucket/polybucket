using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Federation.Services;

public class FederationPeerTokenValidator(
    PolyBucketDbContext context,
    IFederationTokenService tokenService) : IFederationPeerTokenValidator
{
    private const string BearerPrefix = "Bearer ";

    public async Task<FederatedInstance?> ValidateAuthorizationHeaderAsync(
        string? authorizationHeader,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader) ||
            !authorizationHeader.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorizationHeader[BearerPrefix.Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        Guid audienceInstanceId;
        try
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            var audClaim = jwt.Claims.FirstOrDefault(c => c.Type == "aud")?.Value;
            if (!Guid.TryParse(audClaim, out audienceInstanceId) || audienceInstanceId == Guid.Empty)
            {
                return null;
            }
        }
        catch
        {
            return null;
        }

        var instance = await context.FederatedInstances
            .AsNoTracking()
            .FirstOrDefaultAsync(
                i => i.Id == audienceInstanceId && i.IsEnabled && i.Status == FederationStatus.Active,
                cancellationToken);

        if (instance == null)
        {
            return null;
        }

        var isValid = await tokenService.ValidateTokenAsync(token, instance.Id);
        return isValid ? instance : null;
    }
}
