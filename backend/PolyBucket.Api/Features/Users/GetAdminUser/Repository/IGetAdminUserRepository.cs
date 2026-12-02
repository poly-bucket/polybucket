using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Users.GetAdminUser.Repository;

public interface IGetAdminUserRepository
{
    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
