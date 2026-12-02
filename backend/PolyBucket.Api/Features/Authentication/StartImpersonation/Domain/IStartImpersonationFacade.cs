namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;

public interface IStartImpersonationFacade
{
    Task<StartImpersonationResult> StartAsync(StartImpersonationCommand command, CancellationToken cancellationToken = default);
}
