namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;

public interface IStopImpersonationFacade
{
    Task<StopImpersonationResult> StopAsync(StopImpersonationCommand command, CancellationToken cancellationToken = default);
}
