using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Repository;

public class StartImpersonationRepository(PolyBucketDbContext context) : IStartImpersonationRepository
{
    public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return context.Users
            .AsNoTracking()
            .Include(user => user.Role)
            .Include(user => user.UserRoles)
                .ThenInclude(membership => membership.Role)
            .FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
    }
}
