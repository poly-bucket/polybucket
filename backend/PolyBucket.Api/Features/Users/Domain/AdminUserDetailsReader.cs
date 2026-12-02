using PolyBucket.Database.Entities.ACL;
using PolyBucket.Database.Entities.Models;

namespace PolyBucket.Api.Features.Users.Domain;

public static class AdminUserDetailsReader
{
    public static AdminUserDetails FromUser(User user)
    {
        var roleIds = user.UserRoles
            .Select(membership => membership.RoleId)
            .Distinct()
            .ToList();

        if (user.RoleId is Guid primaryRoleId && !roleIds.Contains(primaryRoleId))
        {
            roleIds.Insert(0, primaryRoleId);
        }

        return new AdminUserDetails
        {
            Id = user.Id,
            Email = user.Email,
            PendingEmail = user.PendingEmail,
            EmailVerifiedAt = user.EmailVerifiedAt,
            Username = user.Username,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Bio = user.Bio,
            Country = user.Country,
            WebsiteUrl = user.WebsiteUrl,
            TwitterUrl = user.TwitterUrl,
            InstagramUrl = user.InstagramUrl,
            YouTubeUrl = user.YouTubeUrl,
            IsProfilePublic = user.IsProfilePublic,
            ShowEmail = user.ShowEmail,
            ShowLastLogin = user.ShowLastLogin,
            ShowStatistics = user.ShowStatistics,
            PrimaryRoleId = user.RoleId ?? (roleIds.Count == 0 ? null : roleIds[0]),
            RoleIds = roleIds,
            IsBanned = user.IsBanned,
            IsFederated = user.IsFederated
        };
    }
}
