using System;
using System.Collections.Generic;
using System.IO;
using PolyBucket.Database.Entities.Models.Enums;

namespace PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;

public enum GetModelThumbnailStatus
{
    Ok,
    NotFound,
    Forbidden
}

public sealed class GetModelThumbnailResult
{
    public GetModelThumbnailStatus Status { get; init; }
    public Stream? Content { get; init; }
    public string ContentType { get; init; } = "application/octet-stream";
    public PrivacySettings Privacy { get; init; }

    public static GetModelThumbnailResult NotFound() => new() { Status = GetModelThumbnailStatus.NotFound };

    public static GetModelThumbnailResult Forbidden() => new() { Status = GetModelThumbnailStatus.Forbidden };

    public static GetModelThumbnailResult Ok(Stream content, string contentType, PrivacySettings privacy) => new()
    {
        Status = GetModelThumbnailStatus.Ok,
        Content = content,
        ContentType = contentType,
        Privacy = privacy
    };
}

public sealed record ModelThumbnailRecord(
    Guid Id,
    Guid AuthorId,
    PrivacySettings Privacy,
    string? ThumbnailUrl,
    IReadOnlyList<string?> VersionThumbnailUrls);
