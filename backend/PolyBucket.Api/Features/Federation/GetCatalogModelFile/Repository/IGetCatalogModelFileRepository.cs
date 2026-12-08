using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Federation.GetCatalogModelFile.Repository;

public interface IGetCatalogModelFileRepository
{
    Task<ModelFile?> GetPublicLocalModelFileAsync(Guid modelId, Guid fileId, CancellationToken cancellationToken = default);
}
