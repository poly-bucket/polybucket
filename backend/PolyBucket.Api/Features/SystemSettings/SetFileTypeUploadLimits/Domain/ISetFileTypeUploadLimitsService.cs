namespace PolyBucket.Api.Features.SystemSettings.SetFileTypeUploadLimits.Domain;

public interface ISetFileTypeUploadLimitsService
{
    Task<SetFileTypeUploadLimitsResponse> SetLimitsAsync(
        SetFileTypeUploadLimitsCommand command,
        CancellationToken cancellationToken = default);
}
