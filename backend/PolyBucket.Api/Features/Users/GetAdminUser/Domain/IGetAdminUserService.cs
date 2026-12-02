using PolyBucket.Api.Features.Users.Domain;

namespace PolyBucket.Api.Features.Users.GetAdminUser.Domain;

public interface IGetAdminUserService
{
    Task<AdminUserDetails?> GetAsync(GetAdminUserQuery query, CancellationToken cancellationToken = default);
}
