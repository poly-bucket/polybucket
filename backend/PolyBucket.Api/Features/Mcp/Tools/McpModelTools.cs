using System.ComponentModel;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;
using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.Mcp.Authorization;
using PolyBucket.Api.Features.Models.DownloadModel.Repository;
using PolyBucket.Api.Features.Models.GetModelById.Domain;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Storage;
using ModelDownloadAccessResult = PolyBucket.Api.Features.Files.Domain.ModelDownloadAccessResult;

namespace PolyBucket.Api.Features.Mcp.Tools;

[McpServerToolType]
public sealed class McpModelTools(
    IMediator mediator,
    IDownloadModelRepository downloadModelRepository,
    IModelFileAccessEvaluator accessEvaluator,
    IStorageService storageService,
    IHttpContextAccessor httpContextAccessor)
{
    [McpServerTool]
    [Description("Fetches model metadata by ID.")]
    [Authorize(Policy = McpAuthorizationPolicies.GetModel)]
    public async Task<string> get_model(Guid modelId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await mediator.Send(new GetModelByIdQuery { Id = modelId }, cancellationToken);
            return McpJson.Serialize(response);
        }
        catch (KeyNotFoundException)
        {
            return McpJson.Serialize(new { error = "Model not found." });
        }
        catch (UnauthorizedAccessException)
        {
            return McpJson.Serialize(new { error = "You do not have permission to access this model." });
        }
    }

    [McpServerTool]
    [Description("Returns a short-lived download URL and file metadata for a model.")]
    [Authorize(Policy = McpAuthorizationPolicies.DownloadModel)]
    public async Task<string> download_model(Guid modelId, CancellationToken cancellationToken = default)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user == null)
        {
            return McpJson.Serialize(new { error = "Authentication required." });
        }

        var bundle = await downloadModelRepository.GetBundleForDownloadAsync(modelId, cancellationToken);
        if (bundle == null)
        {
            return McpJson.Serialize(new { error = "Model not found." });
        }

        var modelForAccess = new Model
        {
            Id = bundle.Id,
            Privacy = bundle.Privacy,
            AuthorId = bundle.AuthorId
        };

        var access = await accessEvaluator.CanDownloadModelAsync(modelForAccess, user, cancellationToken);
        if (access != ModelDownloadAccessResult.Allowed)
        {
            return McpJson.Serialize(new { error = "Download not permitted for this model." });
        }

        if (bundle.Files.Count == 0)
        {
            return McpJson.Serialize(new { error = "Model has no files." });
        }

        if (bundle.Files.Count > 1 || bundle.Previews.Count > 0)
        {
            return McpJson.Serialize(new
            {
                modelId,
                multiFile = true,
                fileCount = bundle.Files.Count,
                previewCount = bundle.Previews.Count,
                message = "Use HTTP GET /api/models/{modelId}/download with the same API key to download the ZIP archive."
            });
        }

        var file = bundle.Files[0];
        var objectKey = ExtractObjectKey(file.Path);
        if (string.IsNullOrEmpty(objectKey))
        {
            return McpJson.Serialize(new { error = "Invalid file path format." });
        }

        var downloadUrl = await storageService.GetPresignedUrlAsync(objectKey, TimeSpan.FromHours(1), cancellationToken);
        return McpJson.Serialize(new
        {
            modelId,
            fileName = file.Name,
            mimeType = file.MimeType,
            downloadUrl,
            expiresInSeconds = 3600
        });
    }

    [McpServerTool]
    [Description("Returns instructions for uploading a model via HTTP multipart upload.")]
    [Authorize(Policy = McpAuthorizationPolicies.UploadModel)]
    public Task<string> upload_model(string name, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Task.FromResult(McpJson.Serialize(new { error = "Model name is required." }));
        }

        return Task.FromResult(McpJson.Serialize(new
        {
            uploadEndpoint = "/api/models",
            method = "POST",
            contentType = "multipart/form-data",
            suggestedFields = new
            {
                name = name.Trim(),
                description = description?.Trim()
            },
            message = "Upload binary model files through the HTTP API with the same API key. MCP does not transfer binary payloads."
        }));
    }

    private static string? ExtractObjectKey(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            return null;
        }

        if (!filePath.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            return filePath;
        }

        try
        {
            var uri = new Uri(filePath);
            var pathSegments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            return pathSegments.Length == 0 ? null : string.Join('/', pathSegments);
        }
        catch
        {
            return null;
        }
    }
}