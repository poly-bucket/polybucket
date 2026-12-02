using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Domain;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetApprovedModels.Http;

[Authorize]
[ApiController]
[Route("api/moderation/models")]
[RequirePermission(PermissionConstants.MODERATION_VIEW_QUEUE)]
public class GetApprovedModelsController(IGetApprovedModelsService service) : ControllerBase
{
    private readonly IGetApprovedModelsService _service = service;

    /// <summary>
    /// Returns models a person approved, newest approval first.
    /// </summary>
    /// <param name="page">The page number. The first page is 1.</param>
    /// <param name="pageSize">The number of models on a page. The maximum is 100.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The approved models, with the upload time, the approval time, and the reviewer.</response>
    /// <response code="400">The page or page size is invalid.</response>
    /// <response code="403">The caller cannot view the moderation queue.</response>
    [HttpGet("approved")]
    [ProducesResponseType(typeof(ApprovedModelsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApprovedModelsResponse>> GetApprovedModels(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            return BadRequest("Invalid pagination parameters");
        }

        var result = await _service.GetAsync(page, pageSize, cancellationToken);
        return Ok(result);
    }
}
