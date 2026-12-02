using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Api.Features.Authentication.StartImpersonation.Repository;
using PolyBucket.Api.Settings;
using PolyBucket.Database.Entities.ACL;

namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;

public class StartImpersonationService(
    IStartImpersonationRepository repository,
    IPermissionService permissionService,
    ITokenService tokenService,
    IOptions<AppSettings> appSettings,
    ILogger<StartImpersonationService> logger) : IStartImpersonationService
{
    public async Task<StartImpersonationResult> StartAsync(
        StartImpersonationCommand command,
        CancellationToken cancellationToken = default)
    {
        var settings = appSettings.Value.Impersonation ?? new ImpersonationSettings();
        if (!settings.Enabled)
        {
            return StartImpersonationResult.Fail(StartImpersonationStatus.Disabled, "Impersonation is disabled.");
        }

        if (command.ActorUserId == Guid.Empty)
        {
            return StartImpersonationResult.Fail(
                StartImpersonationStatus.Forbidden,
                "Only an administrator can view the site as another user.");
        }

        if (command.IsAlreadyImpersonating)
        {
            return StartImpersonationResult.Fail(
                StartImpersonationStatus.Forbidden,
                "Return to your account before viewing the site as someone else.");
        }

        if (command.TargetUserId == Guid.Empty)
        {
            return StartImpersonationResult.Fail(StartImpersonationStatus.Invalid, "Select a user.");
        }

        if (command.ActorUserId == command.TargetUserId)
        {
            return StartImpersonationResult.Fail(
                StartImpersonationStatus.Forbidden,
                "You cannot view the site as your own account.");
        }

        if (!await permissionService.IsAdminAsync(command.ActorUserId))
        {
            return StartImpersonationResult.Fail(
                StartImpersonationStatus.Forbidden,
                "Only an administrator can view the site as another user.");
        }

        var actor = await repository.GetByIdAsync(command.ActorUserId, cancellationToken);
        var target = await repository.GetByIdAsync(command.TargetUserId, cancellationToken);
        if (actor == null || target == null)
        {
            return StartImpersonationResult.Fail(StartImpersonationStatus.NotFound, "User not found.");
        }

        if (actor.IsBanned || !UserRoleMembership.IsAdmin(actor))
        {
            return StartImpersonationResult.Fail(
                StartImpersonationStatus.Forbidden,
                "Only an administrator can view the site as another user.");
        }

        if (await permissionService.IsAdminAsync(target.Id) || UserRoleMembership.IsAdmin(target))
        {
            return StartImpersonationResult.Fail(
                StartImpersonationStatus.Forbidden,
                "You cannot view the site as an administrator.");
        }

        var issued = await tokenService.GenerateImpersonationAccessTokenAsync(
            target,
            actor.Id,
            actor.Username,
            ClampExpiryMinutes(settings.AccessTokenExpiryMinutes));

        logger.LogInformation(
            "Administrator {AdminUserId} started viewing the site as user {TargetUserId}.",
            actor.Id,
            target.Id);

        return StartImpersonationResult.Success(new StartImpersonationResponse
        {
            AccessToken = issued.Token,
            AccessTokenExpiresAt = issued.ExpiresAt,
            UserId = target.Id,
            Email = target.Email ?? string.Empty,
            Username = target.Username ?? string.Empty,
            Roles = UserRoleMembership.RoleNames(target),
            ImpersonatorUserId = actor.Id,
            ImpersonatorUsername = actor.Username ?? string.Empty
        });
    }

    private static int ClampExpiryMinutes(int minutes)
    {
        if (minutes < 5)
        {
            return 5;
        }

        if (minutes > 120)
        {
            return 120;
        }

        return minutes;
    }
}
