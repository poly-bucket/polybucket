using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Users.GetAdminUser.Domain;

namespace PolyBucket.Api.Features.Users.GetAdminUser.Http;

[Authorize]
[ApiController]
[Route("api/admin/users")]
[RequirePermission(PermissionConstants.ADMIN_MANAGE_USERS)]
public class GetAdminUserController(IGetAdminUserFacade facade) : ControllerBase
{
    /// <summary>
    /// Gets the account, profile, and roles an admin can edit for one user.
    /// </summary>
    /// <param name="userId">The user to load.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The editable user.</response>
    /// <response code="401">The caller is not signed in.</response>
    /// <response code="403">The caller cannot manage users.</response>
    /// <response code="404">The user does not exist.</response>
    [HttpGet("{userId:guid}")]
    [ProducesResponseType(typeof(GetAdminUserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GetAdminUserResponseDto>> GetAdminUser(Guid userId, CancellationToken cancellationToken)
    {
        var user = await facade.GetAsync(userId, cancellationToken);
        if (user == null)
        {
            return NotFound(new { message = "User not found" });
        }

        return Ok(GetAdminUserMapper.ToDto(user));
    }
}
