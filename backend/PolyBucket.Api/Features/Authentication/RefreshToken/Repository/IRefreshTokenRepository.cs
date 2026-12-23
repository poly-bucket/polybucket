using PolyBucket.Database.Entities.Models;
using RefreshTokenModel = PolyBucket.Database.Entities.Authentication.RefreshToken;

namespace PolyBucket.Api.Features.Authentication.RefreshToken.Repository;

public interface IRefreshTokenRepository
{
    Task<RefreshTokenModel?> GetRefreshTokenAsync(string token);
    Task<User?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task RevokeRefreshTokenAsync(string presentedToken, string reason, string revokedByIp, string? replacedByTokenHash = null);
    Task RevokeAllRefreshTokensForUserAsync(Guid userId, string reason, string revokedByIp);
    Task<RefreshTokenModel> CreateRefreshTokenAsync(RefreshTokenModel refreshToken);
}
