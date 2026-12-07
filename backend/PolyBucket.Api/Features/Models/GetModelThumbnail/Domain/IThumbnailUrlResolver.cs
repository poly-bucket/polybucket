using System;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;

public interface IThumbnailUrlResolver
{
    Task<string?> ResolveAsync(
        Guid modelId,
        PrivacySettings privacy,
        string? thumbnailUrl,
        CancellationToken cancellationToken = default);
}
