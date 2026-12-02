namespace PolyBucket.Api.Features.Authentication.StopImpersonation.Domain;

public sealed class StopImpersonationCommand
{
    public required Guid EffectiveUserId { get; init; }
    public required Guid ImpersonatorUserId { get; init; }
}
