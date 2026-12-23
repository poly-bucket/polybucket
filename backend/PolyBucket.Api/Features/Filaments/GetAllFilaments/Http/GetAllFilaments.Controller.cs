using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Filaments.GetAllFilaments.Domain;

namespace PolyBucket.Api.Features.Filaments.GetAllFilaments.Http;

[Route("api/filaments")]
[ApiController]
[Authorize]
public class GetAllFilamentsController(IGetAllFilamentsService service) : ControllerBase
{
    /// <summary>
    /// Lists all filaments in the shared catalog.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken = default) =>
        Ok(await service.GetAllAsync(cancellationToken));
}