using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Database.Entities.ACL;

public static class UserRoleMembership
{
    public const int AdminPriorityThreshold = 1000;

    public static void EnsurePrimaryMembership(User user)
    {
        if (user.RoleId is not Guid roleId)
        {
            return;
        }

        user.UserRoles ??= new List<UserRole>();
        if (user.UserRoles.Any(membership => membership.RoleId == roleId))
        {
            return;
        }

        user.UserRoles.Add(new UserRole
        {
            UserId = user.Id,
            RoleId = roleId
        });
    }

    public static bool IsAdminRole(Role? role)
    {
        return role != null &&
            (role.Name.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
             role.Priority >= AdminPriorityThreshold);
    }

    public static IReadOnlyList<Role> RolesOf(User user)
    {
        var roles = new List<Role>();
        if (user.Role != null)
        {
            roles.Add(user.Role);
        }

        if (user.UserRoles == null)
        {
            return roles;
        }

        foreach (var membership in user.UserRoles)
        {
            if (membership.Role != null && roles.All(role => role.Id != membership.Role.Id))
            {
                roles.Add(membership.Role);
            }
        }

        return roles;
    }

    public static bool IsAdmin(User user)
    {
        return RolesOf(user).Any(IsAdminRole);
    }

    public static IReadOnlyList<string> RoleNames(User user)
    {
        var names = RolesOf(user)
            .Select(role => role.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return names.Count == 0 ? ["User"] : names;
    }
}
