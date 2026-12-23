namespace PolyBucket.Api.Features.Authentication.Services;

public interface IAuthenticationAccountStateService
{
    Task<bool> CanAuthenticateAsync(Guid userId, CancellationToken cancellationToken = default);
}