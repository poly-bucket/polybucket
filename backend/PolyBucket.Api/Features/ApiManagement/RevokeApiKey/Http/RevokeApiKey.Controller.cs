using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Domain;

namespace PolyBucket.Api.Features.ApiManagement.RevokeApiKey.Http;

[ApiController]
[Route("api/api-keys")]
[Authorize]
public class RevokeApiKeyController(IRevokeApiKeyService service) : ControllerBase
{
    /// <summary>
    /// Revokes an API key owned by the caller, or any key when the caller has API admin access.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeApiKey(
        Guid id,
        [FromBody] RevokeApiKeyRequestDto? request,
        CancellationToken cancellationToken)
    {
        var userIdText = User.FindUserIdClaim();
        if (!Guid.TryParse(userIdText, out var userId))
        {
            return Unauthorized();
        }

        var outcome = await service.RevokeAsync(userId, id, request?.Reason, cancellationToken);
        return outcome.Kind switch
        {
            RevokeApiKeyOutcomeKind.Success => NoContent(),
            RevokeApiKeyOutcomeKind.Forbidden => Forbid(),
            _ => NotFound()
        };
    }
}