using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Api.Features.SystemSettings.GetApiKeyPolicy.Http;
using PolyBucket.Api.Features.SystemSettings.UpdateApiKeyPolicy.Domain;

namespace PolyBucket.Api.Features.SystemSettings.UpdateApiKeyPolicy.Http;

[Authorize]
[ApiController]
[Route("api/system-settings/api-keys")]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class UpdateApiKeyPolicyController(IUpdateApiKeyPolicyService service) : ControllerBase
{
    /// <summary>
    /// Updates the site policy for API key creation and per-role scope ceilings.
    /// </summary>
    [HttpPut]
    [ProducesResponseType(typeof(ApiKeyPolicyResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiKeyPolicyResponseDto>> UpdateApiKeyPolicy(
        [FromBody] UpdateApiKeyPolicyRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var document = new ApiKeyPolicyDocument
        {
            CreationAudience = request.CreationAudience,
            Ceilings = request.Ceilings.ToDictionary(
                pair => pair.Key,
                pair => new ApiKeyRoleCeiling
                {
                    MaxAuthLevel = pair.Value.MaxAuthLevel,
                    Scopes = pair.Value.Scopes ?? Array.Empty<string>()
                },
                StringComparer.Ordinal)
        };

        var result = await service.UpdateAsync(document, cancellationToken);
        if (result.Kind == UpdateApiKeyPolicyResultKind.Invalid)
        {
            return BadRequest(new { message = result.ErrorMessage });
        }

        return Ok(GetApiKeyPolicyController.Map(document));
    }
}