using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Users.GetLikeHistory.Repository;

public interface IGetLikeHistoryRepository
{
    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(DateTime CreatedAt, DateTime? DeletedAt)>> GetLikeSpansAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}

public class GetLikeHistoryRepository(PolyBucketDbContext dbContext) : IGetLikeHistoryRepository
{
    public Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.DeletedAt == null, cancellationToken);

    public async Task<IReadOnlyList<(DateTime CreatedAt, DateTime? DeletedAt)>> GetLikeSpansAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var likes = await dbContext.Likes
            .AsNoTracking()
            .Where(l => l.UserId == userId && l.Type == ModelReactionType.Like)
            .Select(l => new { l.CreatedAt, l.UpdatedAt, l.DeletedAt })
            .ToListAsync(cancellationToken);

        return likes
            .Select(l => (
                l.DeletedAt == null ? l.UpdatedAt ?? l.CreatedAt : l.CreatedAt,
                l.DeletedAt))
            .ToList();
    }
}
