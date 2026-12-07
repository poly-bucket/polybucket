using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Models.GetModelThumbnail.Repository;

public sealed class GetModelThumbnailRepository(PolyBucketDbContext dbContext) : IGetModelThumbnailRepository
{
    public async Task<ModelThumbnailRecord?> GetAsync(Guid modelId, CancellationToken cancellationToken = default)
    {
        var model = await dbContext.Models
            .AsNoTracking()
            .Include(m => m.Versions)
            .FirstOrDefaultAsync(m => m.Id == modelId && m.DeletedAt == null, cancellationToken);

        if (model == null)
        {
            return null;
        }

        return new ModelThumbnailRecord(
            model.Id,
            model.AuthorId,
            model.Privacy,
            model.ThumbnailUrl,
            model.Versions.Select(version => version.ThumbnailUrl).ToList());
    }
}
