using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Users.GetFollowingHistory.Repository;

public interface IGetFollowingHistoryRepository
{
    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(DateTime CreatedAt, DateTime? DeletedAt)>> GetFollowingSpansAsync(
        Guid followerUserId,
        CancellationToken cancellationToken = default);
}

public class GetFollowingHistoryRepository(PolyBucketDbContext dbContext) : IGetFollowingHistoryRepository
{
    public Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.DeletedAt == null, cancellationToken);

    public async Task<IReadOnlyList<(DateTime CreatedAt, DateTime? DeletedAt)>> GetFollowingSpansAsync(
        Guid followerUserId,
        CancellationToken cancellationToken = default)
    {
        var follows = await dbContext.UserFollows
            .AsNoTracking()
            .Where(f => f.FollowerUserId == followerUserId)
            .Select(f => new { f.CreatedAt, f.DeletedAt })
            .ToListAsync(cancellationToken);

        return follows.Select(f => (f.CreatedAt, f.DeletedAt)).ToList();
    }
}
