using PolyBucket.Api.Features.ApiManagement.ListApiKeys.Domain;
using PolyBucket.Database.Entities.ApiManagement;

namespace PolyBucket.Api.Features.ApiManagement.ListApiKeys.Repository;

public interface IListApiKeysRepository
{
    Task<IReadOnlyList<ApiKey>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}