using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Repository;

public interface IStopImpersonationRepository
{
    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
