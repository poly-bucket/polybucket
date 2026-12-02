using Microsoft.Extensions.Logging;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Authentication.StopImpersonation.Repository;
using PolyBucket.Database.Entities.ACL;

namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;

public class StopImpersonationService(
    IStopImpersonationRepository repository,
    IPermissionService permissionService,
    ITokenService tokenService,
    ILogger<StopImpersonationService> logger) : IStopImpersonationService
{
    public async Task<StopImpersonationResult> StopAsync(
        StopImpersonationCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ImpersonatorUserId == Guid.Empty)
        {
            return StopImpersonationResult.Fail(
                StopImpersonationStatus.Forbidden,
                "You are not viewing the site as another user.");
        }

        var admin = await repository.GetByIdAsync(command.ImpersonatorUserId, cancellationToken);
        if (admin == null)
        {
            return StopImpersonationResult.Fail(StopImpersonationStatus.NotFound, "Administrator account not found.");
        }

        if (admin.IsBanned || !UserRoleMembership.IsAdmin(admin) || !await permissionService.IsAdminAsync(admin.Id))
        {
            return StopImpersonationResult.Fail(
                StopImpersonationStatus.Forbidden,
                "Your administrator account can no longer be restored. Sign in again.");
        }

        var issued = await tokenService.GenerateIssuedAccessTokenAsync(admin);
        logger.LogInformation(
            "Administrator {AdminUserId} stopped viewing the site as user {TargetUserId}.",
            admin.Id,
            command.EffectiveUserId);

        return StopImpersonationResult.Success(new StopImpersonationResponse
        {
            AccessToken = issued.Token,
            AccessTokenExpiresAt = issued.ExpiresAt,
            UserId = admin.Id,
            Email = admin.Email ?? string.Empty,
            Username = admin.Username ?? string.Empty,
            Roles = UserRoleMembership.RoleNames(admin)
        });
    }
}
