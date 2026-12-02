using System.ComponentModel.DataAnnotations;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Users.Domain;
using PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Repository;
using PolyBucket.Database.Entities.ACL;

namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Domain;

public class UpdateUserAsAdminService(
    IUpdateUserAsAdminRepository repository,
    IPermissionService permissionService) : IUpdateUserAsAdminService
{
    public async Task<UpdateUserAsAdminResult> UpdateAsync(UpdateUserAsAdminCommand command, CancellationToken cancellationToken = default)
    {
        var user = await repository.GetForUpdateAsync(command.UserId, cancellationToken);
        if (user == null)
        {
            return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.NotFound, "User not found");
        }

        if (user.IsFederated)
        {
            return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Conflict, "A federated account cannot be updated");
        }

        var email = command.Email.Trim();
        var username = command.Username.Trim();
        var fieldError = ValidateFields(email, username, command);
        if (fieldError != null)
        {
            return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Invalid, fieldError);
        }

        var roleIds = command.RoleIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (roleIds.Count == 0)
        {
            return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Invalid, "Select at least one role");
        }

        if (!roleIds.Contains(command.PrimaryRoleId))
        {
            return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Invalid, "The primary role must be one of the selected roles");
        }

        if (await repository.IsEmailTakenAsync(user.Id, email, cancellationToken))
        {
            return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Conflict, "Email is already registered");
        }

        if (await repository.IsUsernameTakenAsync(user.Id, username, cancellationToken))
        {
            return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Conflict, "Username is already taken");
        }

        var roles = await repository.GetActiveRolesAsync(roleIds, cancellationToken);
        if (roles.Count != roleIds.Count)
        {
            return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Invalid, "One or more roles are missing or inactive");
        }

        var actorIsAdmin = await permissionService.IsAdminAsync(command.ActorUserId);
        foreach (var role in roles)
        {
            if (!await permissionService.CanManageRoleAsync(command.ActorUserId, role.Id))
            {
                return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Forbidden, "Insufficient privileges to assign this role");
            }

            if (UserRoleMembership.IsAdminRole(role) && !actorIsAdmin)
            {
                return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Forbidden, "Only administrators can assign the admin role");
            }
        }

        if (command.ActorUserId == user.Id &&
            actorIsAdmin &&
            roles.All(role => !UserRoleMembership.IsAdminRole(role)))
        {
            return UpdateUserAsAdminResult.Fail(UpdateUserAsAdminStatus.Forbidden, "You cannot remove the admin role from your own account");
        }

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            user.Email = email;
            user.EmailVerifiedAt = null;
            user.PendingEmail = null;
        }

        user.Username = username;
        user.FirstName = EmptyToNull(command.FirstName);
        user.LastName = EmptyToNull(command.LastName);
        user.Bio = EmptyToNull(command.Bio);
        user.Country = EmptyToNull(command.Country);
        user.WebsiteUrl = EmptyToNull(command.WebsiteUrl);
        user.TwitterUrl = EmptyToNull(command.TwitterUrl);
        user.InstagramUrl = EmptyToNull(command.InstagramUrl);
        user.YouTubeUrl = EmptyToNull(command.YouTubeUrl);
        user.IsProfilePublic = command.IsProfilePublic;
        user.ShowEmail = command.ShowEmail;
        user.ShowLastLogin = command.ShowLastLogin;
        user.ShowStatistics = command.ShowStatistics;

        repository.ReplaceMemberships(user, roleIds, command.PrimaryRoleId);
        await repository.SaveAsync(cancellationToken);

        return UpdateUserAsAdminResult.Success(AdminUserDetailsReader.FromUser(user));
    }

    private static string? ValidateFields(string email, string username, UpdateUserAsAdminCommand command)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256 || !new EmailAddressAttribute().IsValid(email))
        {
            return "Enter a valid email address";
        }

        if (username.Length < 3 || username.Length > 50)
        {
            return "Username must be 3 to 50 characters";
        }

        if (TextTooLong(command.FirstName, 100) || TextTooLong(command.LastName, 100))
        {
            return "Names must be 100 characters or fewer";
        }

        if (TextTooLong(command.Bio, 500))
        {
            return "Bio must be 500 characters or fewer";
        }

        if (TextTooLong(command.Country, 100))
        {
            return "Country must be 100 characters or fewer";
        }

        if (!IsOptionalUrl(command.WebsiteUrl) ||
            !IsOptionalUrl(command.TwitterUrl) ||
            !IsOptionalUrl(command.InstagramUrl) ||
            !IsOptionalUrl(command.YouTubeUrl))
        {
            return "Enter a full address that starts with http:// or https://";
        }

        return null;
    }

    private static bool TextTooLong(string? value, int max)
    {
        return value != null && value.Trim().Length > max;
    }

    private static bool IsOptionalUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= 500 &&
            Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private static string? EmptyToNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }
}
