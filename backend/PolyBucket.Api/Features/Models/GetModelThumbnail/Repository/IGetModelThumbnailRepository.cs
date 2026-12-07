using System;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;

namespace PolyBucket.Api.Features.Models.GetModelThumbnail.Repository;

public interface IGetModelThumbnailRepository
{
    Task<ModelThumbnailRecord?> GetAsync(Guid modelId, CancellationToken cancellationToken = default);
}
