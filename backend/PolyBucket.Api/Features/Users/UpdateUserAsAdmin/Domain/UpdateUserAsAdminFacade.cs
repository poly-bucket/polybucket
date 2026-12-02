namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Domain;

public class UpdateUserAsAdminFacade(IUpdateUserAsAdminService service) : IUpdateUserAsAdminFacade
{
    public Task<UpdateUserAsAdminResult> UpdateAsync(UpdateUserAsAdminCommand command, CancellationToken cancellationToken = default)
    {
        return service.UpdateAsync(command, cancellationToken);
    }
}
