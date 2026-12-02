namespace PolyBucket.Api.Features.Authentication.StartImpersonation.Domain;

public sealed class StartImpersonationCommand
{
    public required Guid ActorUserId { get; init; }
    public required Guid TargetUserId { get; init; }
    public required bool IsAlreadyImpersonating { get; init; }
}
