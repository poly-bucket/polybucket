using PolyBucket.Api.Features.Users.Domain;

namespace PolyBucket.Api.Features.Users.GetAdminUser.Domain;

public class GetAdminUserFacade(IGetAdminUserService service) : IGetAdminUserFacade
{
    public Task<AdminUserDetails?> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return service.GetAsync(new GetAdminUserQuery { UserId = userId }, cancellationToken);
    }
}
