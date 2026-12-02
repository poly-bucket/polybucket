using PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;

namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Http;

public static class StartImpersonationMapper
{
    public static StartImpersonationResponseDto ToDto(StartImpersonationResponse response) =>
        new()
        {
            AccessToken = response.AccessToken,
            AccessTokenExpiresAt = response.AccessTokenExpiresAt,
            User = new StartImpersonationUserDto
            {
                Id = response.UserId,
                Email = response.Email,
                Username = response.Username,
                Roles = response.Roles,
                ImpersonatorUserId = response.ImpersonatorUserId,
                ImpersonatorUsername = response.ImpersonatorUsername
            }
        };
}
