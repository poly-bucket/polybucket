namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;

public interface IStartImpersonationService
{
    Task<StartImpersonationResult> StartAsync(StartImpersonationCommand command, CancellationToken cancellationToken = default);
}
