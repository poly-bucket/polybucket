namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public enum ApiKeyRequestAuthenticationOutcome
{
    NotAttempted,
    Succeeded,
    Failed
}

public sealed record ApiKeyRequestAuthenticationResult(
    ApiKeyRequestAuthenticationOutcome Outcome,
    string? FailureDetail = null)
{
    public static ApiKeyRequestAuthenticationResult NotAttempted { get; } =
        new(ApiKeyRequestAuthenticationOutcome.NotAttempted);

    public static ApiKeyRequestAuthenticationResult Succeeded { get; } =
        new(ApiKeyRequestAuthenticationOutcome.Succeeded);

    public static ApiKeyRequestAuthenticationResult Failed(string? detail = null) =>
        new(ApiKeyRequestAuthenticationOutcome.Failed, detail);
}