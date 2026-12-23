using PolyBucket.Api.Features.SystemSettings.ApplyStorageSetup.Repository;
using Microsoft.EntityFrameworkCore;

namespace PolyBucket.Api.Features.SystemSettings.ApplyStorageSetup.Domain;

public class ApplyStorageSetupService(
    IApplyStorageSetupRepository repository,
    IHostApplicationLifetime lifetime,
    ILogger<ApplyStorageSetupService> logger) : IApplyStorageSetupService
{
    public async Task<ApplyStorageSetupResponse> ApplyStorageSetupAsync(
        ApplyStorageSetupCommand request,
        CancellationToken cancellationToken = default)
    {
        var systemSetup = await repository.Context.SystemSetups.FirstOrDefaultAsync(cancellationToken);
        if (systemSetup == null || !systemSetup.IsStorageConfigured)
        {
            return new ApplyStorageSetupResponse
            {
                Success = false,
                Message = "Save and test object storage settings before applying.",
                RestartScheduled = false
            };
        }

        logger.LogWarning(
            "Scheduling API restart to apply object storage configuration. TriggeredByUserId={TriggeredByUserId}",
            request.TriggeredByUserId);

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(1), lifetime.ApplicationStopping).ConfigureAwait(false);
                lifetime.StopApplication();
            }
            catch (OperationCanceledException)
            {
            }
        }, CancellationToken.None);

        return new ApplyStorageSetupResponse
        {
            Success = true,
            Message = "Object storage settings saved. The API is restarting to connect to object storage.",
            RestartScheduled = true
        };
    }
}