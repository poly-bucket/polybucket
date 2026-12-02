using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PolyBucket.Api.Common;
using PolyBucket.Api.Extensions;
using PolyBucket.Api.Features.Authentication.Impersonation;
using PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;

namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Http;

[Authorize]
[ApiController]
[Route("api/auth/impersonation")]
public class StopImpersonationController(IStopImpersonationFacade facade) : ControllerBase
{
    /// <summary>
    /// Ends an impersonation session and returns an access token for the original administrator.
    /// Stopping stays available when impersonation is turned off, so an administrator is not stuck.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">An access token for the administrator account.</response>
    /// <response code="401">The caller is not signed in.</response>
    /// <response code="403">The caller is not impersonating a user, or the administrator account is no longer valid.</response>
    /// <response code="404">The administrator account does not exist.</response>
    [HttpPost("stop")]
    [EnableRateLimiting(RequestSecurityServiceCollectionExtensions.AuthStandardPolicy)]
    [ProducesResponseType(typeof(StopImpersonationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StopImpersonationResponseDto>> StopImpersonation(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindUserIdClaim(), out var effectiveUserId))
        {
            return Unauthorized(new { message = "Invalid authentication token" });
        }

        if (!Guid.TryParse(User.FindFirst(ImpersonationClaims.ImpersonatorSubject)?.Value, out var impersonatorUserId))
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You are not viewing the site as another user." });
        }

        var result = await facade.StopAsync(new StopImpersonationCommand
        {
            EffectiveUserId = effectiveUserId,
            ImpersonatorUserId = impersonatorUserId
        }, cancellationToken);

        return result.Status switch
        {
            StopImpersonationStatus.Success => Ok(StopImpersonationMapper.ToDto(result.Session!)),
            StopImpersonationStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = result.Message }),
            StopImpersonationStatus.NotFound => NotFound(new { message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new { message = "An unexpected error occurred" })
        };
    }
}
