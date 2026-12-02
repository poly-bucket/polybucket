using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Repository;

public class UpdateUserAsAdminRepository(PolyBucketDbContext context) : IUpdateUserAsAdminRepository
{
    public Task<User?> GetForUpdateAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return context.Users
            .Include(user => user.UserRoles)
            .FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
    }

    public Task<bool> IsEmailTakenAsync(Guid userId, string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.ToLower();
        return context.Users.AnyAsync(
            user => user.Id != userId && user.Email.ToLower() == normalized,
            cancellationToken);
    }

    public Task<bool> IsUsernameTakenAsync(Guid userId, string username, CancellationToken cancellationToken = default)
    {
        var normalized = username.ToLower();
        return context.Users.AnyAsync(
            user => user.Id != userId && user.Username.ToLower() == normalized,
            cancellationToken);
    }

    public Task<List<Role>> GetActiveRolesAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken cancellationToken = default)
    {
        return context.Roles
            .Where(role => roleIds.Contains(role.Id) && role.IsActive)
            .ToListAsync(cancellationToken);
    }

    public void ReplaceMemberships(User user, IReadOnlyCollection<Guid> roleIds, Guid primaryRoleId)
    {
        var desired = roleIds.Distinct().ToHashSet();
        foreach (var membership in user.UserRoles.Where(membership => !desired.Contains(membership.RoleId)).ToList())
        {
            user.UserRoles.Remove(membership);
            context.UserRoles.Remove(membership);
        }

        var current = user.UserRoles.Select(membership => membership.RoleId).ToHashSet();
        foreach (var roleId in desired.Where(roleId => !current.Contains(roleId)))
        {
            user.UserRoles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = roleId
            });
        }

        user.RoleId = primaryRoleId;
        user.UpdatedAt = DateTime.UtcNow;
    }

    public Task SaveAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}
