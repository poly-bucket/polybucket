using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Common;
using PolyBucket.Api.Features.ApiManagement.ListApiKeys.Domain;

namespace PolyBucket.Api.Features.ApiManagement.ListApiKeys.Http;

[ApiController]
[Route("api/api-keys")]
[Authorize]
public class ListApiKeysController(IListApiKeysService service) : ControllerBase
{
    /// <summary>
    /// Lists API keys owned by the authenticated user.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ApiKeySummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<ApiKeySummaryDto>>> ListApiKeys(CancellationToken cancellationToken)
    {
        var userIdText = User.FindUserIdClaim();
        if (!Guid.TryParse(userIdText, out var userId))
        {
            return Unauthorized();
        }

        var items = await service.ListForUserAsync(userId, cancellationToken);
        var dto = items.Select(i => new ApiKeySummaryDto
        {
            Id = i.Id,
            Name = i.Name,
            Key = i.Key,
            Description = i.Description,
            Scopes = i.Scopes,
            EffectiveScopes = i.EffectiveScopes,
            Permissions = i.Permissions,
            IsActive = i.IsActive,
            ExpiresAt = i.ExpiresAt,
            LastUsedAt = i.LastUsedAt,
            RateLimitPerHour = i.RateLimitPerHour,
            RateLimitPerDay = i.RateLimitPerDay,
            TotalRequests = i.TotalRequests,
            RevokedAt = i.RevokedAt,
            CreatedAt = i.CreatedAt
        }).ToList();

        return Ok(dto);
    }
}