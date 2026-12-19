using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ApiManagement.GetApiKeyOptions.Domain;

namespace PolyBucket.Api.Features.ApiManagement.GetApiKeyOptions.Http;

[ApiController]
[Route("api/api-keys")]
[Authorize]
public class GetApiKeyOptionsController(IGetApiKeyOptionsService service) : ControllerBase
{
    /// <summary>
    /// Returns API key creation options for the authenticated user based on site policy.
    /// </summary>
    [HttpGet("options")]
    [ProducesResponseType(typeof(GetApiKeyOptionsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<GetApiKeyOptionsResponseDto>> GetApiKeyOptions(CancellationToken cancellationToken)
    {
        var userIdText = User.FindUserIdClaim();
        if (!Guid.TryParse(userIdText, out var userId))
        {
            return Unauthorized();
        }

        var options = await service.GetForUserAsync(userId, cancellationToken);
        return Ok(new GetApiKeyOptionsResponseDto
        {
            CanCreate = options.CanCreate,
            MaxAuthLevel = options.MaxAuthLevel,
            Scopes = options.Scopes.Select(s => new ApiKeyScopeOptionDto
            {
                Id = s.Id,
                Label = s.Label,
                AuthLevel = s.AuthLevel,
                McpTools = s.McpTools
            }).ToList()
        });
    }
}