using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Filaments.UpdateFilament.Domain;

namespace PolyBucket.Api.Features.Filaments.UpdateFilament.Http;

[Route("api/filaments")]
[ApiController]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class UpdateFilamentController(IUpdateFilamentService service) : ControllerBase
{
    /// <summary>
    /// Updates a filament record in the shared catalog.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFilamentCommand command, CancellationToken cancellationToken = default)
    {
        command.Id = id;
        var filament = await service.UpdateAsync(command, cancellationToken);
        return filament == null ? NotFound() : Ok(filament);
    }
}