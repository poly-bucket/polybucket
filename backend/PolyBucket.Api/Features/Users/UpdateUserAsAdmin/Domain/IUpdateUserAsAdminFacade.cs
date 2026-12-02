namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Domain;

public interface IUpdateUserAsAdminFacade
{
    Task<UpdateUserAsAdminResult> UpdateAsync(UpdateUserAsAdminCommand command, CancellationToken cancellationToken = default);
}
