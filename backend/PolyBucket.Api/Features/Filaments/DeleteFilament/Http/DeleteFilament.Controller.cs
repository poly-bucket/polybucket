using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Filaments.DeleteFilament.Domain;

namespace PolyBucket.Api.Features.Filaments.DeleteFilament.Http;

[Route("api/filaments")]
[ApiController]
[Authorize]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class DeleteFilamentController(IDeleteFilamentService service) : ControllerBase
{
    /// <summary>
    /// Deletes a filament record from the shared catalog.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        var deleted = await service.DeleteAsync(new DeleteFilamentCommand { Id = id }, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}