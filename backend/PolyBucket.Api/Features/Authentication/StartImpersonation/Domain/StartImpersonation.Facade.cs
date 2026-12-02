namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;

public class StartImpersonationFacade(IStartImpersonationService service) : IStartImpersonationFacade
{
    public Task<StartImpersonationResult> StartAsync(StartImpersonationCommand command, CancellationToken cancellationToken = default)
    {
        return service.StartAsync(command, cancellationToken);
    }
}
