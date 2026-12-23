using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Database.Persistence;
using RefreshTokenModel = PolyBucket.Database.Entities.Authentication.RefreshToken;

namespace PolyBucket.Api.Features.Authentication.Logout.Repository;

public class LogoutRepository(PolyBucketDbContext context) : ILogoutRepository
{
    private readonly PolyBucketDbContext _context = context;

    public Task<RefreshTokenModel?> GetRefreshTokenAsync(string token) =>
        RefreshTokenLookup.FindByPresentedTokenAsync(_context, token);

    public async Task RevokeRefreshTokenAsync(string presentedToken, string reason, string revokedByIp)
    {
        var refreshToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == TokenHasher.Hash(presentedToken) || rt.Token == presentedToken);
        if (refreshToken != null)
        {
            refreshToken.RevokedAt = DateTime.UtcNow;
            refreshToken.ReasonRevoked = reason;
            refreshToken.RevokedByIp = revokedByIp;
            await _context.SaveChangesAsync();
        }
    }
}
