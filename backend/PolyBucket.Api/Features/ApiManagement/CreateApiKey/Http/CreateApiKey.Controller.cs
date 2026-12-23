using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ApiManagement.CreateApiKey.Domain;

namespace PolyBucket.Api.Features.ApiManagement.CreateApiKey.Http;

[ApiController]
[Route("api/api-keys")]
[Authorize]
public class CreateApiKeyController(ICreateApiKeyService service) : ControllerBase
{
    /// <summary>
    /// Creates a new API key for the authenticated user. The secret is returned only once.
    /// Returns 400 when validation fails, including an ExpiresAt value that is not in the future.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreateApiKeyResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateApiKey(
        [FromBody] CreateApiKeyRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userIdText = User.FindUserIdClaim();
        if (!Guid.TryParse(userIdText, out var userId))
        {
            return Unauthorized();
        }

        var command = new CreateApiKeyCommand(
            request.Name,
            request.Description,
            request.Scopes,
            request.ExpiresAt,
            request.RateLimitPerHour,
            request.RateLimitPerDay);

        var result = await service.CreateAsync(userId, command, cancellationToken);
        if (result.IsForbidden)
        {
            return Forbid();
        }

        if (result.ErrorMessage is not null)
        {
            return BadRequest(new { message = result.ErrorMessage });
        }

        var response = result.Response!;
        var dto = new CreateApiKeyResponseDto
        {
            Id = response.Id,
            Name = response.Name,
            Key = response.Key,
            Secret = response.Secret,
            BearerToken = response.BearerToken,
            Scopes = response.Scopes,
            Permissions = response.Permissions,
            ExpiresAt = response.ExpiresAt,
            RateLimitPerHour = response.RateLimitPerHour,
            RateLimitPerDay = response.RateLimitPerDay,
            CreatedAt = response.CreatedAt
        };

        return Created($"/api/api-keys/{dto.Id}", dto);
    }
}