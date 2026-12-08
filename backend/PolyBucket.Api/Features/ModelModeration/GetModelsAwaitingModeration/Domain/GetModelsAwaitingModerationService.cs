using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.ModelModeration.GetModelsAwaitingModeration.Repository;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using System.Threading;
using System.Threading.Tasks;

namespace PolyBucket.Api.Features.ModelModeration.GetModelsAwaitingModeration.Domain;

public class GetModelsAwaitingModerationService(
    IGetModelsAwaitingModerationRepository repository,
    IThumbnailUrlResolver thumbnailUrlResolver) : IGetModelsAwaitingModerationService
{
    private readonly IGetModelsAwaitingModerationRepository _repository = repository;
    private readonly IThumbnailUrlResolver _thumbnailUrlResolver = thumbnailUrlResolver;

    public async Task<ModelsAwaitingModerationResponse> GetAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var response = await _repository.GetPendingAsync(page, pageSize, cancellationToken);
        foreach (var item in response.Items)
        {
            var rawKind = ClassifyThumbnail(item.ThumbnailUrl);
            item.ThumbnailUrl = await _thumbnailUrlResolver.ResolveAsync(
                item.Id,
                item.Privacy,
                item.ThumbnailUrl,
                cancellationToken);
            // #region agent log
            try
            {
                var line = System.Text.Json.JsonSerializer.Serialize(new
                {
                    sessionId = "431a5d",
                    runId = "post-fix",
                    hypothesisId = "A",
                    location = "GetModelsAwaitingModerationService.cs:GetAsync",
                    message = "resolved queue thumbnail",
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    data = new
                    {
                        id = item.Id,
                        rawKind,
                        resolvedKind = ClassifyThumbnail(item.ThumbnailUrl)
                    }
                });
                foreach (var path in new[]
                {
                    "/home/dodecuplet/git/polybucket/.cursor/debug-431a5d.log",
                    "/tmp/debug-431a5d.log",
                    "/app/backend/debug-431a5d.log"
                })
                {
                    try
                    {
                        System.IO.File.AppendAllText(path, line + "\n");
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            // #endregion
        }

        return response;
    }

    private static string ClassifyThumbnail(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "empty";
        var trimmed = url.Trim();
        if (trimmed.StartsWith("http://", System.StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("https://", System.StringComparison.OrdinalIgnoreCase)) return "absolute";
        if (trimmed.StartsWith("/api/", System.StringComparison.Ordinal)) return "stable";
        if (trimmed.StartsWith("models/", System.StringComparison.Ordinal)
            || trimmed.StartsWith("previews/", System.StringComparison.Ordinal)) return "object-key";
        return "other";
    }
}
