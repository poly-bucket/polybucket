using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PolyBucket.Api.Features.Users.GetUserModels.Repository;

namespace PolyBucket.Api.Features.Users.GetUserModels.Domain;

public class GetUserModelsService(IGetUserModelsRepository repository, IStorageService storageService) : IGetUserModelsService
{
    private static readonly TimeSpan ThumbnailUrlLifetime = TimeSpan.FromHours(1);

    public async Task<GetUserModelsResult> GetUserPublicModelsAsync(GetUserModelsQuery query, CancellationToken cancellationToken = default)
    {
        var result = await repository.GetUserPublicModelsAsync(query, cancellationToken);

        foreach (var model in result.Models)
        {
            var thumbnailUrl = model.ThumbnailUrl;
            if (string.IsNullOrWhiteSpace(thumbnailUrl) || IsAbsoluteHttpUrl(thumbnailUrl))
            {
                continue;
            }

            model.ThumbnailUrl = await storageService.GetPresignedUrlAsync(
                thumbnailUrl,
                ThumbnailUrlLifetime,
                cancellationToken);
        }

        // #region agent log
        try
        {
            var sample = result.Models.Take(6).Select(model =>
            {
                var raw = model.ThumbnailUrl;
                var path = string.IsNullOrEmpty(raw) ? "" : raw.Split('?')[0];
                var ext = path.Contains('.') ? path[(path.LastIndexOf('.') + 1)..].ToLowerInvariant() : "";
                var kind = string.IsNullOrEmpty(raw)
                    ? "empty"
                    : IsAbsoluteHttpUrl(raw)
                        ? "absolute"
                        : "object-key";
                return new { name = model.Name, kind, ext, hasQuery = raw != null && raw.Contains('?') };
            });
            var line = System.Text.Json.JsonSerializer.Serialize(new
            {
                sessionId = "2c9bd1",
                runId = "post-fix",
                hypothesisId = "A",
                location = "GetUserModelsService.cs:GetUserPublicModelsAsync",
                message = "thumbnail uri after selection",
                data = sample,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
            System.IO.File.AppendAllText("/home/dodecuplet/git/polybucket/.cursor/debug-2c9bd1.log", line + "\n");
        }
        catch
        {
        }
        // #endregion

        return result;
    }

    private static bool IsAbsoluteHttpUrl(string value) =>
        value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
}
