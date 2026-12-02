using PolyBucket.Api.Features.Users.Domain;
using PolyBucket.Api.Features.Users.GetAdminUser.Repository;

namespace PolyBucket.Api.Features.Users.GetAdminUser.Domain;

public class GetAdminUserService(IGetAdminUserRepository repository) : IGetAdminUserService
{
    public async Task<AdminUserDetails?> GetAsync(GetAdminUserQuery query, CancellationToken cancellationToken = default)
    {
        var user = await repository.GetByIdAsync(query.UserId, cancellationToken);
        return user == null ? null : AdminUserDetailsReader.FromUser(user);
    }
}
