using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using RefreshTokenModel = PolyBucket.Database.Entities.Authentication.RefreshToken;

namespace PolyBucket.Api.Features.Authentication.RefreshToken.Repository;

public class RefreshTokenRepository(PolyBucketDbContext context) : IRefreshTokenRepository
{
    private readonly PolyBucketDbContext _context = context;

    public Task<RefreshTokenModel?> GetRefreshTokenAsync(string token) =>
        RefreshTokenLookup.FindByPresentedTokenAsync(_context, token);

    public Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return _context.Users
            .Include(u => u.Role)
            .Include(u => u.UserRoles)
                .ThenInclude(membership => membership.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null, cancellationToken);
    }

    public async Task RevokeRefreshTokenAsync(string presentedToken, string reason, string revokedByIp, string? replacedByTokenHash = null)
    {
        var refreshToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == TokenHasher.Hash(presentedToken) || rt.Token == presentedToken);
        if (refreshToken != null)
        {
            refreshToken.RevokedAt = DateTime.UtcNow;
            refreshToken.ReasonRevoked = reason;
            refreshToken.RevokedByIp = revokedByIp;
            if (!string.IsNullOrEmpty(replacedByTokenHash))
            {
                refreshToken.ReplacedByToken = replacedByTokenHash;
            }

            await _context.SaveChangesAsync();
        }
    }

    public async Task RevokeAllRefreshTokensForUserAsync(Guid userId, string reason, string revokedByIp)
    {
        var userRefreshTokens = await _context.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ToListAsync();
        foreach (var token in userRefreshTokens)
        {
            token.RevokedAt = DateTime.UtcNow;
            token.ReasonRevoked = reason;
            token.RevokedByIp = revokedByIp;
        }

        if (userRefreshTokens.Count > 0)
        {
            await _context.SaveChangesAsync();
        }
    }

    public async Task<RefreshTokenModel> CreateRefreshTokenAsync(RefreshTokenModel refreshToken)
    {
        await _context.RefreshTokens.AddAsync(refreshToken);
        await _context.SaveChangesAsync();
        return refreshToken;
    }
}
