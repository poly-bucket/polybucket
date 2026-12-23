using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Persistence;
using RefreshTokenEntity = PolyBucket.Database.Entities.Authentication.RefreshToken;

namespace PolyBucket.Api.Features.Authentication.Services;

public static class RefreshTokenLookup
{
    public static Task<RefreshTokenEntity?> FindByPresentedTokenAsync(
        PolyBucketDbContext context,
        string presentedToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(presentedToken))
        {
            return Task.FromResult<RefreshTokenEntity?>(null);
        }

        var hash = TokenHasher.Hash(presentedToken);
        return context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == hash || rt.Token == presentedToken, cancellationToken);
    }

    public static Task<RefreshTokenEntity?> FindByPresentedTokenNoTrackingAsync(
        IQueryable<RefreshTokenEntity> query,
        string presentedToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(presentedToken))
        {
            return Task.FromResult<RefreshTokenEntity?>(null);
        }

        var hash = TokenHasher.Hash(presentedToken);
        return query.FirstOrDefaultAsync(rt => rt.Token == hash || rt.Token == presentedToken, cancellationToken);
    }
}