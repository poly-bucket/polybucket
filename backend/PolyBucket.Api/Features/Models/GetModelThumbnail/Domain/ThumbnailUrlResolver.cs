using System;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;

public sealed class ThumbnailUrlResolver(IStorageService storageService) : IThumbnailUrlResolver
{
    private static readonly TimeSpan PrivateCoverLifetime = TimeSpan.FromHours(1);

    public async Task<string?> ResolveAsync(
        Guid modelId,
        PrivacySettings privacy,
        string? thumbnailUrl,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(thumbnailUrl))
        {
            return null;
        }

        if (ModelCoverPath.IsAbsoluteHttpUrl(thumbnailUrl))
        {
            return thumbnailUrl;
        }

        if (privacy == PrivacySettings.Private)
        {
            return await storageService.GetPresignedUrlAsync(thumbnailUrl, PrivateCoverLifetime, cancellationToken);
        }

        var fileName = ModelCoverPath.FileName(thumbnailUrl);
        if (fileName == null)
        {
            return await storageService.GetPresignedUrlAsync(thumbnailUrl, PrivateCoverLifetime, cancellationToken);
        }

        return ModelCoverPath.StablePath(modelId, fileName);
    }
}
