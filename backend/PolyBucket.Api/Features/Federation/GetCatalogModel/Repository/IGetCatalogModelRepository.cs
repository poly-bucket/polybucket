using PolyBucket.Api.Features.Federation.GetCatalog.Http;

namespace PolyBucket.Api.Features.Federation.GetCatalogModel.Repository;

public interface IGetCatalogModelRepository
{
    Task<CatalogModelDto?> GetPublicLocalModelAsync(Guid modelId, CancellationToken cancellationToken = default);
}
