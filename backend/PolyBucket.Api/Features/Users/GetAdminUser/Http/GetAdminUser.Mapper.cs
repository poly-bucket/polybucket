using PolyBucket.Api.Features.Users.Domain;

namespace PolyBucket.Api.Features.Users.GetAdminUser.Http;

public static class GetAdminUserMapper
{
    public static GetAdminUserResponseDto ToDto(AdminUserDetails user)
    {
        return new GetAdminUserResponseDto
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
            PrimaryRoleId = user.PrimaryRoleId,
            RoleIds = user.RoleIds,
            IsBanned = user.IsBanned,
            IsFederated = user.IsFederated
        };
    }
}
