using PolyBucket.Database.Entities.Models;
using PolyBucket.Api.Features.Authentication.Domain;
using System.Security.Claims;

namespace PolyBucket.Api.Features.Authentication.Services
{
    public interface ITokenService
    {
        string GenerateAccessToken(User user);
        Task<string> GenerateAccessTokenAsync(User user);
        Task<IssuedAccessToken> GenerateIssuedAccessTokenAsync(User user);
        Task<IssuedAccessToken> GenerateImpersonationAccessTokenAsync(
            User user,
            Guid impersonatorUserId,
            string impersonatorUsername,
            int expiryMinutes);
        string GenerateRefreshToken();
        ClaimsPrincipal? ValidateAccessToken(string token);
        AuthenticationResponse GenerateAuthenticationResponse(User user);
        Task<AuthenticationResponse> GenerateAuthenticationResponseAsync(User user);
        string GeneratePasswordResetToken();
        string GenerateEmailVerificationToken();
    }
} 