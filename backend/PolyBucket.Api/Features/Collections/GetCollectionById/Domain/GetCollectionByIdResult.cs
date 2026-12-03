using PolyBucket.Api.Features.Collections.GetCollectionById.Http;

namespace PolyBucket.Api.Features.Collections.GetCollectionById.Domain;

public sealed class GetCollectionByIdResult
{
    public GetCollectionByIdResponseDto? Collection { get; init; }
    public bool RequiresPassword { get; init; }

    public static GetCollectionByIdResult Success(GetCollectionByIdResponseDto collection) =>
        new() { Collection = collection };

    public static GetCollectionByIdResult NotFound() => new();

    public static GetCollectionByIdResult PasswordRequired() =>
        new() { RequiresPassword = true };
}
