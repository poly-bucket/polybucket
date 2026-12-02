namespace PolyBucket.Api.Features.Authentication.Services;

public sealed record IssuedAccessToken(string Token, DateTime ExpiresAt);
