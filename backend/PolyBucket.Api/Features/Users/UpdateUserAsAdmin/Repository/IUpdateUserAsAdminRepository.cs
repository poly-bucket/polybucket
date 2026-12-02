using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Repository;

public interface IUpdateUserAsAdminRepository
{
    Task<User?> GetForUpdateAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsEmailTakenAsync(Guid userId, string email, CancellationToken cancellationToken = default);
    Task<bool> IsUsernameTakenAsync(Guid userId, string username, CancellationToken cancellationToken = default);
    Task<List<Role>> GetActiveRolesAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken cancellationToken = default);
    void ReplaceMemberships(User user, IReadOnlyCollection<Guid> roleIds, Guid primaryRoleId);
    Task SaveAsync(CancellationToken cancellationToken = default);
}
