using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.ACL.Authorization;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.SystemSettings.GetApiKeyPolicy.Domain;

namespace PolyBucket.Api.Features.SystemSettings.GetApiKeyPolicy.Http;

[Authorize]
[ApiController]
[Route("api/system-settings/api-keys")]
[RequirePermission(PermissionConstants.ADMIN_SYSTEM_SETTINGS)]
public class GetApiKeyPolicyController(IGetApiKeyPolicyService service) : ControllerBase
{
    /// <summary>
    /// Get the site policy for API key creation and per-role scope ceilings.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiKeyPolicyResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ApiKeyPolicyResponseDto>> GetApiKeyPolicy(CancellationToken cancellationToken)
    {
        var policy = await service.GetAsync(cancellationToken);
        return Ok(Map(policy));
    }

    internal static ApiKeyPolicyResponseDto Map(global::PolyBucket.Api.Features.ApiManagement.Domain.ApiKeyPolicyDocument policy) =>
        new()
        {
            CreationAudience = policy.CreationAudience,
            Ceilings = policy.Ceilings.ToDictionary(
                pair => pair.Key,
                pair => new ApiKeyRoleCeilingDto
                {
                    MaxAuthLevel = pair.Value.MaxAuthLevel,
                    Scopes = pair.Value.Scopes ?? Array.Empty<string>()
                },
                StringComparer.Ordinal)
        };
}