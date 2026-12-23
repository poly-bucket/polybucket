using Microsoft.AspNetCore.Mvc;

namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public static class ApiKeyHttpAuthorizationProblems
{
    public static IActionResult InvalidApiKey(string? detail = null) =>
        new UnauthorizedObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Invalid API key",
            Detail = string.IsNullOrWhiteSpace(detail) ? "The API key is missing, invalid, or revoked." : detail
        })
        {
            StatusCode = StatusCodes.Status401Unauthorized
        };
}