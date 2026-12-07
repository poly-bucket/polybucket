using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Repository;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;

public sealed class GetModelThumbnailService(
    IGetModelThumbnailRepository repository,
    IStorageService storageService,
    IPermissionService permissionService) : IGetModelThumbnailService
{
    public async Task<GetModelThumbnailResult> GetAsync(
        Guid modelId,
        string fileName,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        var model = await repository.GetAsync(modelId, cancellationToken);
        if (model == null)
        {
            return GetModelThumbnailResult.NotFound();
        }

        var objectKey = MatchCoverKey(model, fileName);
        if (objectKey == null)
        {
            return GetModelThumbnailResult.NotFound();
        }

        if (!await CanViewAsync(model, user))
        {
            return GetModelThumbnailResult.Forbidden();
        }

        var content = await storageService.DownloadAsync(objectKey, cancellationToken);
        return GetModelThumbnailResult.Ok(content, ContentTypeFor(objectKey), model.Privacy);
    }

    internal static string? MatchCoverKey(ModelThumbnailRecord model, string fileName)
    {
        var wanted = fileName.Trim();
        if (wanted.Length == 0)
        {
            return null;
        }

        foreach (var key in CoverKeys(model))
        {
            var name = ModelCoverPath.FileName(key);
            if (name != null && string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase))
            {
                return key;
            }
        }

        return null;
    }

    private static IEnumerable<string?> CoverKeys(ModelThumbnailRecord model)
    {
        yield return model.ThumbnailUrl;
        foreach (var versionThumbnail in model.VersionThumbnailUrls)
        {
            yield return versionThumbnail;
        }
    }

    private async Task<bool> CanViewAsync(ModelThumbnailRecord model, ClaimsPrincipal user)
    {
        if (model.Privacy is PrivacySettings.Public or PrivacySettings.Unlisted)
        {
            return true;
        }

        if (model.Privacy != PrivacySettings.Private)
        {
            return false;
        }

        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var currentUserId))
        {
            return false;
        }

        if (model.AuthorId == currentUserId)
        {
            return true;
        }

        if (await permissionService.IsAdminAsync(currentUserId))
        {
            return true;
        }

        var role = await permissionService.GetUserRoleAsync(currentUserId);
        return role?.Name.Equals("Moderator", StringComparison.OrdinalIgnoreCase) == true;
    }

    private static string ContentTypeFor(string objectKey)
    {
        var name = ModelCoverPath.FileName(objectKey) ?? objectKey;
        var extension = name.Contains('.') ? name[(name.LastIndexOf('.') + 1)..] : string.Empty;
        return extension.ToLowerInvariant() switch
        {
            "jpg" or "jpeg" => "image/jpeg",
            "png" => "image/png",
            "gif" => "image/gif",
            "webp" => "image/webp",
            "bmp" => "image/bmp",
            _ => "application/octet-stream"
        };
    }
}
