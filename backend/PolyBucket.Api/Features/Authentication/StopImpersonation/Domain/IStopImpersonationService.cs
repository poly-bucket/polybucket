namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;

public interface IStopImpersonationService
{
    Task<StopImpersonationResult> StopAsync(StopImpersonationCommand command, CancellationToken cancellationToken = default);
}
