using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Domain;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Repository;

public class GetModelModerationStatusRepository(PolyBucketDbContext context) : IGetModelModerationStatusRepository
{
    private readonly PolyBucketDbContext _context = context;

    public Task<Guid?> GetAuthorIdAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        return _context.Models
            .AsNoTracking()
            .Where(m => m.Id == modelId && m.DeletedAt == null)
            .Select(m => (Guid?)m.AuthorId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ModelModerationStatusSnapshot?> GetSnapshotAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        var record = await _context.ModelModerationRecords
            .AsNoTracking()
            .Where(r => r.ModelId == modelId)
            .Select(r => new
            {
                r.Status,
                r.SubmittedAt,
                r.ReviewedAt,
                r.ReviewedByUserId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (record == null)
        {
            return null;
        }

        string? reviewedByUsername = null;
        if (record.ReviewedByUserId is Guid reviewerId)
        {
            reviewedByUsername = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == reviewerId)
                .Select(u => u.Username)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new ModelModerationStatusSnapshot
        {
            Status = record.Status,
            SubmittedAt = record.SubmittedAt,
            ReviewedAt = record.ReviewedAt,
            ReviewedByUsername = reviewedByUsername
        };
    }
}
