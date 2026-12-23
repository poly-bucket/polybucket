using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Filaments.CreateFilament.Domain;

namespace PolyBucket.Api.Features.Filaments.CreateFilament.Http;

[Route("api/filaments")]
[ApiController]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class CreateFilamentController(ICreateFilamentService service) : ControllerBase
{
    /// <summary>
    /// Creates a filament record in the shared catalog.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] CreateFilamentCommand command, CancellationToken cancellationToken = default)
    {
        var filament = await service.CreateAsync(command, cancellationToken);
        return CreatedAtAction(nameof(Create), new { id = filament.Id }, filament);
    }
}