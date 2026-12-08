using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Federation.Services;

public interface IFederationImportService
{
    Task<Model> ImportModelAsync(
        string instanceId,
        string remoteModelId,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default);

    Task<Model> ImportFromCatalogModelAsync(
        FederatedInstance instance,
        FederatedModel stagedModel,
        CatalogModelDto catalogModel,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<Model> RefreshImportedModelAsync(
        FederatedInstance instance,
        FederatedModel stagedModel,
        CatalogModelDto catalogModel,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}
