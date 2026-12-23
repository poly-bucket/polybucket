using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Files.Http;
using PolyBucket.Api.Features.Models.DownloadModel.Domain;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.Models.DownloadModel.Http;

[ApiController]
[Route("api/models")]
public class DownloadModelController : ControllerBase
{
    private readonly IDownloadModelService _downloadModelService;

    public DownloadModelController(IDownloadModelService downloadModelService)
    {
        _downloadModelService = downloadModelService;
    }

    /// <summary>
    /// Download a model as a single file or a ZIP of files and previews.
    /// Callers may authenticate with a JWT session or an API key (Authorization Bearer pb_&lt;key&gt;.&lt;secret&gt; or X-API-Key).
    /// </summary>
    [HttpGet("{id}/download")]
    [AllowAnonymous]
    [ServiceFilter(typeof(RequireModelDownloadAuthorizationFilter))]
    [Produces("application/octet-stream", "application/zip", "application/json")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DownloadModel(Guid id, CancellationToken cancellationToken = default)
    {
        var outcome = await _downloadModelService.DownloadAsync(id, User, cancellationToken);
        return outcome.Kind switch
        {
            DownloadModelOutcomeKind.NotFound => NotFound(outcome.Message),
            DownloadModelOutcomeKind.Unauthorized => Unauthorized(outcome.Message),
            DownloadModelOutcomeKind.Disabled => StatusCode(403, outcome.Message),
            DownloadModelOutcomeKind.Forbid => StatusCode(403, outcome.Message),
            DownloadModelOutcomeKind.Error => StatusCode(500, outcome.Message),
            DownloadModelOutcomeKind.OkSingleFile when outcome.FileStream != null && outcome.FileName != null && outcome.FileContentType != null
                => this.WithModelDownloadCountHeaders(
                    File(outcome.FileStream, outcome.FileContentType, outcome.FileName),
                    outcome.Downloads,
                    outcome.Counted),
            DownloadModelOutcomeKind.OkZip when outcome.ZipBytes != null && outcome.ZipFileName != null
                => this.WithModelDownloadCountHeaders(
                    File(outcome.ZipBytes, "application/zip", outcome.ZipFileName),
                    outcome.Downloads,
                    outcome.Counted),
            _ => StatusCode(500, "An error occurred while downloading the model")
        };
    }
}
