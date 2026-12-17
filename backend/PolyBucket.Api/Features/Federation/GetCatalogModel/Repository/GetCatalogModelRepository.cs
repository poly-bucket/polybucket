using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.GetCatalog.Repository;

namespace PolyBucket.Api.Features.Federation.GetCatalogModel.Repository;

public class GetCatalogModelRepository(PolyBucketDbContext context) : IGetCatalogModelRepository
{
    public Task<CatalogModelDto?> GetPublicLocalModelAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        return context.Models
            .AsNoTracking()
            .Where(m => m.Id == modelId && !m.IsFederated && m.IsPublic)
            .Select(CatalogModelProjection.ToDto)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
