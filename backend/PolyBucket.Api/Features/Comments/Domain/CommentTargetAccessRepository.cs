using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Comments.Domain;

public class CommentTargetAccessRepository(PolyBucketDbContext context) : ICommentTargetAccessRepository
{
    public async Task<CommentTargetModelSnapshot?> GetModelAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        return await context.Models
            .AsNoTracking()
            .Where(m => m.Id == modelId && m.DeletedAt == null)
            .Select(m => new CommentTargetModelSnapshot(m.AuthorId, m.Privacy, m.IsPublic))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CommentTargetCollectionSnapshot?> GetCollectionAsync(Guid collectionId, CancellationToken cancellationToken = default)
    {
        return await context.Collections
            .AsNoTracking()
            .Where(c => c.Id == collectionId && c.DeletedAt == null)
            .Select(c => new CommentTargetCollectionSnapshot(
                c.OwnerId,
                c.Visibility,
                c.PasswordHash != null && c.PasswordHash != ""))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CommentTargetUserSnapshot?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && u.DeletedAt == null)
            .Select(u => new CommentTargetUserSnapshot(u.IsProfilePublic))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CommentTargetCommentSnapshot?> GetCommentTargetAsync(Guid commentId, CancellationToken cancellationToken = default)
    {
        return await context.EnhancedComments
            .AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(c => new CommentTargetCommentSnapshot(c.TargetId, c.TargetType))
            .FirstOrDefaultAsync(cancellationToken);
    }
}