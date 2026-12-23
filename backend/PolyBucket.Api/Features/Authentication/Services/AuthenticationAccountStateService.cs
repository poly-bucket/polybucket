using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Authentication.Services;

public class AuthenticationAccountStateService(PolyBucketDbContext context) : IAuthenticationAccountStateService
{
    public async Task<bool> CanAuthenticateAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        return AuthenticationAccountState.CanAuthenticate(user);
    }
}