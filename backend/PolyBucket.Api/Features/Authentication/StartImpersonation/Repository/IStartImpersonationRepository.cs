using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Repository;

public interface IStartImpersonationRepository
{
    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
