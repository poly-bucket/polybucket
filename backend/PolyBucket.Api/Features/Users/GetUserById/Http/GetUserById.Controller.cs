using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Users.GetUserById.Domain;

namespace PolyBucket.Api.Features.Users.GetUserById.Http;

[ApiController]
[Route("api/users")]
[Authorize]
public class GetUserByIdController(
    IGetUserByIdService getUserByIdService,
    IPermissionService permissionService,
    ILogger<GetUserByIdController> logger) : ControllerBase
{
    /// <summary>
    /// Gets limited user fields by id for authenticated callers.
    /// Email is returned only for the profile owner, users with admin.view.user.details, or when the owner enabled ShowEmail.
    /// Private profiles return only the username to other viewers.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(200, Type = typeof(GetUserByIdResult))]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    [ProducesResponseType(500)]
    [Produces("application/json")]
    public async Task<ActionResult<GetUserByIdResult>> GetUserById([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            Guid? requestingUserId = null;
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userIdClaim, out var parsedUserId))
            {
                requestingUserId = parsedUserId;
            }

            var canViewUserDetails = requestingUserId.HasValue
                && await permissionService.HasPermissionAsync(
                    requestingUserId.Value,
                    PermissionConstants.ADMIN_VIEW_USER_DETAILS);

            var query = new GetUserByIdQuery
            {
                Id = id,
                RequestingUserId = requestingUserId,
                CanViewUserDetails = canViewUserDetails
            };

            var user = await getUserByIdService.GetUserByIdAsync(query, cancellationToken);
            return user;
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving user with ID {Id}", id);
            return StatusCode(500, new { message = "An error occurred while retrieving the user" });
        }
    }
}