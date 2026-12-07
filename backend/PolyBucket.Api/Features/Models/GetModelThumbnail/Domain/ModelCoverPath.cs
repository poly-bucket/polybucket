using System;

namespace PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;

public static class ModelCoverPath
{
    public static bool IsAbsoluteHttpUrl(string value) =>
        value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    public static string? FileName(string? objectKey)
    {
        if (string.IsNullOrWhiteSpace(objectKey) || IsAbsoluteHttpUrl(objectKey))
        {
            return null;
        }

        var path = objectKey.Split('?', 2)[0].Trim().TrimEnd('/');
        var slash = path.LastIndexOf('/');
        var name = slash >= 0 ? path[(slash + 1)..] : path;
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }

    public static string StablePath(Guid modelId, string fileName) =>
        $"/api/models/{modelId}/thumbnail/{Uri.EscapeDataString(fileName)}";
}
