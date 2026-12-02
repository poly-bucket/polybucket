namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Domain;

public interface IUpdateUserAsAdminService
{
    Task<UpdateUserAsAdminResult> UpdateAsync(UpdateUserAsAdminCommand command, CancellationToken cancellationToken = default);
}
