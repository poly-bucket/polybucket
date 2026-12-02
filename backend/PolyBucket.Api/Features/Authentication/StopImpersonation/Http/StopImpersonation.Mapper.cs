using PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;

namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Http;

public static class StopImpersonationMapper
{
    public static StopImpersonationResponseDto ToDto(StopImpersonationResponse response) =>
        new()
        {
            AccessToken = response.AccessToken,
            AccessTokenExpiresAt = response.AccessTokenExpiresAt,
            User = new StopImpersonationUserDto
            {
                Id = response.UserId,
                Email = response.Email,
                Username = response.Username,
                Roles = response.Roles
            }
        };
}
