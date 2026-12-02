using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PolyBucket.Api.Common;
using PolyBucket.Api.Extensions;
using PolyBucket.Api.Features.Authentication.Impersonation;
using PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;

namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Http;

[Authorize]
[ApiController]
[Route("api/auth/impersonation")]
public class StartImpersonationController(IStartImpersonationFacade facade) : ControllerBase
{
    /// <summary>
    /// Issues a short-lived access token so an administrator can use the site as another user.
    /// The target cannot be an administrator. The feature must be enabled in application settings.
    /// </summary>
    /// <param name="request">The user to view the site as.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The impersonation access token.</response>
    /// <response code="400">The request does not name a user.</response>
    /// <response code="401">The caller is not signed in.</response>
    /// <response code="403">The caller is not an administrator, or the target is an administrator.</response>
    /// <response code="404">Impersonation is disabled, or the user does not exist.</response>
    [HttpPost]
    [EnableRateLimiting(RequestSecurityServiceCollectionExtensions.AuthStrictPolicy)]
    [ProducesResponseType(typeof(StartImpersonationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StartImpersonationResponseDto>> StartImpersonation(
        [FromBody] StartImpersonationRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        if (!Guid.TryParse(User.FindUserIdClaim(), out var actorUserId))
        {
            return Unauthorized(new { message = "Invalid authentication token" });
        }

        var result = await facade.StartAsync(new StartImpersonationCommand
        {
            ActorUserId = actorUserId,
            TargetUserId = request.UserId,
            IsAlreadyImpersonating = User.FindFirst(ImpersonationClaims.ImpersonatorSubject) != null
        }, cancellationToken);

        return result.Status switch
        {
            StartImpersonationStatus.Success => Ok(StartImpersonationMapper.ToDto(result.Session!)),
            StartImpersonationStatus.Invalid => BadRequest(new { message = result.Message }),
            StartImpersonationStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = result.Message }),
            StartImpersonationStatus.NotFound => NotFound(new { message = result.Message }),
            StartImpersonationStatus.Disabled => NotFound(new { message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new { message = "An unexpected error occurred" })
        };
    }
}
