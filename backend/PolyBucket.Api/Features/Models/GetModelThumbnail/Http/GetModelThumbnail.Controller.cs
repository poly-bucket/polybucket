using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Models.GetModelThumbnail.Http;

[ApiController]
[Route("api/models")]
public class GetModelThumbnailController(IGetModelThumbnailService service) : ControllerBase
{
    /// <summary>
    /// Gets a model cover image.
    /// </summary>
    /// <param name="modelId">The model id.</param>
    /// <param name="fileName">The cover file name.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    [HttpGet("{modelId:guid}/thumbnail/{fileName}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetModelThumbnail(
        [FromRoute] Guid modelId,
        [FromRoute] string fileName,
        CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(modelId, fileName, User, cancellationToken);
        return result.Status switch
        {
            GetModelThumbnailStatus.NotFound => NotFound(),
            GetModelThumbnailStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
            _ when result.Content != null => FileWithCache(result),
            _ => NotFound()
        };
    }

    private FileStreamResult FileWithCache(GetModelThumbnailResult result)
    {
        Response.Headers.CacheControl = result.Privacy == PrivacySettings.Public
            ? "public, max-age=86400, immutable"
            : "private, max-age=3600";
        return File(result.Content!, result.ContentType);
    }
}
