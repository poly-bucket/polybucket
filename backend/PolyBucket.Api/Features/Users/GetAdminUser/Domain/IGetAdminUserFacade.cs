using PolyBucket.Api.Features.Users.Domain;

namespace PolyBucket.Api.Features.Users.GetAdminUser.Domain;

public interface IGetAdminUserFacade
{
    Task<AdminUserDetails?> GetAsync(Guid userId, CancellationToken cancellationToken = default);
}
