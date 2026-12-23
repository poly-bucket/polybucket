using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Filaments.GetFilamentById.Domain;

namespace PolyBucket.Api.Features.Filaments.GetFilamentById.Http;

[Route("api/filaments")]
[ApiController]
[Authorize]
public class GetFilamentByIdController(IGetFilamentByIdService service) : ControllerBase
{
    /// <summary>
    /// Returns a filament record by identifier.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var filament = await service.GetByIdAsync(new GetFilamentByIdQuery { Id = id }, cancellationToken);
        return filament == null ? NotFound() : Ok(filament);
    }
}