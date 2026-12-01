using System.Security.Claims;
using PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Repository;

namespace PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Domain;

public class SetFileTypeUploadLimitsService(
    ISetFileTypeUploadLimitsRepository repository,
    IHttpContextAccessor httpContextAccessor,
    ILogger<SetFileTypeUploadLimitsService> logger) : ISetFileTypeUploadLimitsService
{
    private readonly ISetFileTypeUploadLimitsRepository _repository = repository;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
    private readonly ILogger<SetFileTypeUploadLimitsService> _logger = logger;

    public async Task<SetFileTypeUploadLimitsResponse> SetLimitsAsync(
        SetFileTypeUploadLimitsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.MaxPerUpload is int value && (value < 1 || value > 1000))
        {
            return new SetFileTypeUploadLimitsResponse
            {
                Success = false,
                Message = "Max per upload must be between 1 and 1000."
            };
        }

        var distinctIds = (command.Ids ?? []).Distinct().ToList();
        var fileTypes = command.ApplyToAll
            ? await _repository.GetAllFileTypesAsync(cancellationToken)
            : await _repository.GetFileTypesByIdsAsync(distinctIds, cancellationToken);

        var results = new List<SetFileTypeUploadLimitsItemResult>();
        if (!command.ApplyToAll)
        {
            var foundIds = fileTypes.Select(ft => ft.Id).ToHashSet();
            foreach (var id in distinctIds)
            {
                if (!foundIds.Contains(id))
                {
                    results.Add(new SetFileTypeUploadLimitsItemResult
                    {
                        Id = id,
                        Success = false,
                        Message = "File type settings not found."
                    });
                }
            }
        }

        var userId = ResolveUserId();
        var limitMessage = command.MaxPerUpload is int limit
            ? $"Type file limit set to {limit}"
            : "Type file limit cleared";

        foreach (var fileType in fileTypes)
        {
            fileType.MaxPerUpload = command.MaxPerUpload;
            fileType.UpdatedAt = DateTime.UtcNow;
            if (userId.HasValue)
            {
                fileType.UpdatedById = userId.Value;
            }

            results.Add(new SetFileTypeUploadLimitsItemResult
            {
                Id = fileType.Id,
                FileExtension = fileType.FileExtension,
                Success = true,
                Message = limitMessage
            });
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var updatedCount = results.Count(r => r.Success);
        var failedCount = results.Count(r => !r.Success);
        _logger.LogInformation(
            "Set type file limit for {UpdatedCount} file types. ApplyToAll={ApplyToAll}. MaxPerUpload={MaxPerUpload}",
            updatedCount,
            command.ApplyToAll,
            command.MaxPerUpload);

        return new SetFileTypeUploadLimitsResponse
        {
            Success = failedCount == 0,
            Message = failedCount == 0
                ? "File type upload limits updated successfully"
                : "Some file type upload limits could not be updated",
            UpdatedCount = updatedCount,
            FailedCount = failedCount,
            Results = results
        };
    }

    private Guid? ResolveUserId()
    {
        var userIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return userId;
        }

        return null;
    }
}
