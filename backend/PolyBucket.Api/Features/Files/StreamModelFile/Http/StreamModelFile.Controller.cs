using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolyBucket.Api.Features.Files.Http;
using PolyBucket.Api.Features.Files.StreamModelFile.Domain;

namespace PolyBucket.Api.Features.Files.StreamModelFile.Http;

[ApiController]
[Route("api/files")]
public class StreamModelFileController(IStreamModelFileService service) : ControllerBase
{
    /// <summary>
    /// Stream a named file from a model; optionally records a download when requested.
    /// </summary>
    [HttpGet("stream/model/{modelId}/{fileName}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [AllowAnonymous]
    [ServiceFilter(typeof(RequireModelDownloadAuthorizationFilter))]
    [Produces("application/octet-stream", "application/json")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> StreamModelFile(
        string modelId,
        string fileName,
        [FromQuery] bool recordDownload = false,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(modelId, out var modelGuid))
        {
            return BadRequest("Model id must be a GUID");
        }

        try
        {
            var result = await service.StreamAsync(modelGuid, fileName, recordDownload, HttpContext, User, cancellationToken);
            return result.Status switch
            {
                StreamModelFileStatus.ModelNotFound => NotFound("Model not found"),
                StreamModelFileStatus.Unauthorized => Unauthorized("Sign in is required to download this file"),
                StreamModelFileStatus.Disabled => StatusCode(403, "Model downloads are disabled on this site"),
                StreamModelFileStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, "You do not have permission to access this model"),
                StreamModelFileStatus.FileNotFound => NotFound($"File '{Uri.UnescapeDataString(fileName)}' not found. Available files: {result.AvailableFilesMessage}"),
                StreamModelFileStatus.InvalidPath => StatusCode(500, "Invalid file path format"),
                StreamModelFileStatus.StorageMissing => NotFound("File not found in storage"),
                StreamModelFileStatus.Success when result.Content != null => BuildFileResult(result),
                _ => StatusCode(500, "An error occurred while streaming the file")
            };
        }
        catch (Exception)
        {
            return StatusCode(500, "An error occurred while streaming the file");
        }
    }

    private FileStreamResult BuildFileResult(StreamModelFileResult result)
    {
        Response.Headers.Append("Content-Disposition", $"attachment; filename=\"{result.FileName}\"");
        Response.Headers.Append("Cache-Control", "public, max-age=3600");
        if (result.DownloadCounted || result.Downloads > 0)
        {
            Response.ApplyModelDownloadCountHeaders(result.Downloads, result.DownloadCounted);
        }

        return File(result.Content!, result.MimeType ?? "application/octet-stream");
    }
}
