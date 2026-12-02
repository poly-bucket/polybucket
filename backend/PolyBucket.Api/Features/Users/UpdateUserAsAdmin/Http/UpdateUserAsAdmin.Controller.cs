using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Domain;

namespace PolyBucket.Api.Features.Users.UpdateUserAsAdmin.Http;

[Authorize]
[ApiController]
[Route("api/admin/users")]
[RequirePermission(PermissionConstants.ADMIN_MANAGE_USERS)]
public class UpdateUserAsAdminController(IUpdateUserAsAdminFacade facade) : ControllerBase
{
    /// <summary>
    /// Replaces the account, profile, and roles an admin can edit for one user.
    /// </summary>
    /// <param name="userId">The user to update.</param>
    /// <param name="request">The replacement account, profile, and roles.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The updated user.</response>
    /// <response code="400">The request is invalid.</response>
    /// <response code="401">The caller is not signed in.</response>
    /// <response code="403">The caller cannot assign one of the roles.</response>
    /// <response code="404">The user does not exist.</response>
    /// <response code="409">The email or username is already used, or the account is federated.</response>
    [HttpPut("{userId:guid}")]
    [ProducesResponseType(typeof(UpdateUserAsAdminResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UpdateUserAsAdminResponseDto>> UpdateUserAsAdmin(
        Guid userId,
        [FromBody] UpdateUserAsAdminRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var actorUserId))
        {
            return Unauthorized();
        }

        var result = await facade.UpdateAsync(new UpdateUserAsAdminCommand
        {
            ActorUserId = actorUserId,
            UserId = userId,
            Email = request.Email,
            Username = request.Username,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Bio = request.Bio,
            Country = request.Country,
            WebsiteUrl = request.WebsiteUrl,
            TwitterUrl = request.TwitterUrl,
            InstagramUrl = request.InstagramUrl,
            YouTubeUrl = request.YouTubeUrl,
            IsProfilePublic = request.IsProfilePublic,
            ShowEmail = request.ShowEmail,
            ShowLastLogin = request.ShowLastLogin,
            ShowStatistics = request.ShowStatistics,
            PrimaryRoleId = request.PrimaryRoleId,
            RoleIds = request.RoleIds
        }, cancellationToken);

        return result.Status switch
        {
            UpdateUserAsAdminStatus.Success => Ok(UpdateUserAsAdminMapper.ToDto(result.User!)),
            UpdateUserAsAdminStatus.Invalid => BadRequest(new { message = result.Message }),
            UpdateUserAsAdminStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = result.Message }),
            UpdateUserAsAdminStatus.NotFound => NotFound(new { message = result.Message }),
            UpdateUserAsAdminStatus.Conflict => Conflict(new { message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new { message = "An unexpected error occurred" })
        };
    }
}
