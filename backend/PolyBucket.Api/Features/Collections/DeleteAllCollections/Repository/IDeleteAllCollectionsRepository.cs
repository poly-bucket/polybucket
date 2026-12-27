using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Collections.DeleteAllCollections.Repository
{
    public interface IDeleteAllCollectionsRepository
    {
        Task<string?> GetUserPasswordHashAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<int> DeleteAllCollectionsAndReturnCountAsync(CancellationToken cancellationToken = default);
    }
}
