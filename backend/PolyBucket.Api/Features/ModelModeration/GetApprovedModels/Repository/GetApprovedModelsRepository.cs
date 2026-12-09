using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Domain;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Repository;

public class GetApprovedModelsRepository(PolyBucketDbContext context) : IGetApprovedModelsRepository
{
    private readonly PolyBucketDbContext _context = context;

    public async Task<ApprovedModelsResponse> GetApprovedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var approved = _context.ModelModerationRecords
            .AsNoTracking()
            .Where(r => r.Status == ModelModerationStatus.Approved && r.ReviewedByUserId != null);

        var query =
            from record in approved
            join model in _context.Models.AsNoTracking() on record.ModelId equals model.Id
            where model.DeletedAt == null
            orderby record.ReviewedAt descending
            select new
            {
                model.Id,
                model.Name,
                model.ThumbnailUrl,
                model.Privacy,
                model.AuthorId,
                model.CreatedAt,
                record.ReviewedAt,
                record.ReviewedByUserId
            };

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = pageSize > 0 ? (int)Math.Ceiling(totalCount / (double)pageSize) : 0;

        var rows = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var userIds = rows
            .Select(r => r.AuthorId)
            .Concat(rows.Where(r => r.ReviewedByUserId.HasValue).Select(r => r.ReviewedByUserId!.Value))
            .Distinct()
            .ToList();
        var usernames = await _context.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Username, cancellationToken);

        var modelIds = rows.Select(r => r.Id).ToList();
        var fileFormats = await LoadFileFormatsAsync(modelIds, cancellationToken);

        var items = rows.Select(row => new ApprovedModelItem
        {
            Id = row.Id,
            Name = row.Name,
            ThumbnailUrl = row.ThumbnailUrl,
            Privacy = row.Privacy,
            FileFormat = fileFormats.GetValueOrDefault(row.Id) ?? string.Empty,
            AuthorUsername = usernames.GetValueOrDefault(row.AuthorId) ?? string.Empty,
            CreatedAt = row.CreatedAt,
            ReviewedAt = row.ReviewedAt,
            ReviewedByUsername = row.ReviewedByUserId is Guid reviewerId
                ? usernames.GetValueOrDefault(reviewerId) ?? string.Empty
                : string.Empty
        }).ToList();

        return new ApprovedModelsResponse
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    private async Task<Dictionary<Guid, string>> LoadFileFormatsAsync(
        List<Guid> modelIds,
        CancellationToken cancellationToken)
    {
        if (modelIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var files = await _context.ModelFiles
            .AsNoTracking()
            .Where(file => modelIds.Contains(file.ModelId))
            .OrderBy(file => file.CreatedAt)
            .Select(file => new { file.ModelId, file.Name })
            .ToListAsync(cancellationToken);

        return files
            .GroupBy(file => file.ModelId)
            .ToDictionary(
                group => group.Key,
                group => Path.GetExtension(group.First().Name).TrimStart('.'));
    }
}
