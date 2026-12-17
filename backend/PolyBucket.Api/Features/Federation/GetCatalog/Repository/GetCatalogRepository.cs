using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;

namespace PolyBucket.Api.Features.Federation.GetCatalog.Repository;

public class GetCatalogRepository(PolyBucketDbContext context) : IGetCatalogRepository
{
    public async Task<(int TotalCount, List<CatalogModelDto> Models)> GetCatalogPageAsync(int page, int pageSize, DateTime? since, CancellationToken cancellationToken = default)
    {
        var query = context.Models
            .Where(m => !m.IsFederated && m.IsPublic)
            .Include(m => m.Author)
            .AsQueryable();

        if (since.HasValue)
            query = query.Where(m => m.UpdatedAt > since.Value || m.CreatedAt > since.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var models = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(CatalogModelProjection.ToDto)
            .ToListAsync(cancellationToken);

        return (totalCount, models);
    }
}
