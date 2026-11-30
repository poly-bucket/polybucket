using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.Notifications.GetUnreadNotificationCount.Domain;

namespace PolyBucket.Api.Features.Notifications.GetUnreadNotificationCount.Http;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class GetUnreadNotificationCountController(IGetUnreadNotificationCountService service) : ControllerBase
{
    /// <summary>
    /// Gets how many unread notifications the signed-in user has.
    /// </summary>
    /// <remarks>Cheap enough to poll; the header bell calls this periodically. Pass <paramref name="type"/> to count one notification type.</remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="type">When set, count only unread notifications of this type. Omit it to count every unread notification.</param>
    /// <response code="200">The unread count.</response>
    /// <response code="400">The type value is not a known notification type.</response>
    /// <response code="401">The caller is not signed in.</response>
    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(UnreadNotificationCountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken, [FromQuery] NotificationType? type = null)
    {
        if (!Guid.TryParse(User.FindUserIdClaim(), out var userId))
        {
            return Unauthorized();
        }

        Response.Headers.CacheControl = "no-store";
        return Ok(new UnreadNotificationCountResponse(await service.GetUnreadCountAsync(userId, type, cancellationToken)));
    }
}

public record UnreadNotificationCountResponse(int Count);
