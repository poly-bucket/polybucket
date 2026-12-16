using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Models.LikeModel.Domain;
using PolyBucket.Api.Features.Models.LikeModel.Http;
using PolyBucket.Api.Features.Models.RemoveModelDislike.Domain;

namespace PolyBucket.Api.Features.Models.RemoveModelDislike.Http;

[Authorize]
[ApiController]
[Route("api/models")]
public class RemoveModelDislikeController(IRemoveModelDislikeService service) : ControllerBase
{
    [HttpDelete("{id}/dislike")]
    [ProducesResponseType(typeof(ModelReactionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RemoveDislike(string id, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var modelId))
        {
            return BadRequest("Model id must be a GUID");
        }

        var outcome = await service.RemoveDislikeAsync(modelId, User, cancellationToken);
        return outcome.Change switch
        {
            ModelReactionChange.NotFound => NotFound(),
            ModelReactionChange.Forbidden => Forbid(),
            _ => Ok(ModelReactionResponse.From(outcome))
        };
    }
}
