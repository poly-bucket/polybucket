namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;

public class StopImpersonationFacade(IStopImpersonationService service) : IStopImpersonationFacade
{
    public Task<StopImpersonationResult> StopAsync(StopImpersonationCommand command, CancellationToken cancellationToken = default)
    {
        return service.StopAsync(command, cancellationToken);
    }
}
