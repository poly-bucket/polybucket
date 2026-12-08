using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Federation.GetCatalogModelFile.Repository;

public class GetCatalogModelFileRepository(PolyBucketDbContext context) : IGetCatalogModelFileRepository
{
    public Task<ModelFile?> GetPublicLocalModelFileAsync(Guid modelId, Guid fileId, CancellationToken cancellationToken = default)
    {
        return context.ModelFiles
            .AsNoTracking()
            .FirstOrDefaultAsync(
                f => f.Id == fileId
                    && f.ModelId == modelId
                    && !f.Model.IsFederated
                    && f.Model.IsPublic,
                cancellationToken);
    }
}
