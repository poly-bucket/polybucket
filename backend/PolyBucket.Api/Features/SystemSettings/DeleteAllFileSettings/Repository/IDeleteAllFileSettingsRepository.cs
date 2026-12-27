using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.SystemSettings.DeleteAllFileSettings.Repository
{
    public interface IDeleteAllFileSettingsRepository
    {
        Task<string?> GetUserPasswordHashAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<int> DeleteAllFileSettingsAndReturnCountAsync(Guid deletedById, CancellationToken cancellationToken = default);
    }
}
