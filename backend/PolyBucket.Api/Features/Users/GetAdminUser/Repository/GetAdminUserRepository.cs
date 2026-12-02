using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Users.GetAdminUser.Repository;

public class GetAdminUserRepository(PolyBucketDbContext context) : IGetAdminUserRepository
{
    public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return context.Users
            .AsNoTracking()
            .Include(user => user.UserRoles)
            .FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
    }
}
