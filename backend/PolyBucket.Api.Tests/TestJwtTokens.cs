using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace PolyBucket.Api.Tests;

public static class TestJwtTokens
{
    public const string JwtSecret = "test-jwt-secret-key-for-testing-purposes-only-32-chars";
    private const string Issuer = "polybucket-test-api";
    private const string Audience = "polybucket-test-client";

    public static string Create(string userId)
    {
        return Create(userId, impersonatorId: null);
    }

    public static string Create(string userId, string? impersonatorId, params string[] roles)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(ClaimTypes.NameIdentifier, userId),
            new(PolyBucket.Api.Features.Authentication.Services.TokenService.EmailVerifiedClaim, "true"),
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim("role", role));
        }

        if (!string.IsNullOrEmpty(impersonatorId))
        {
            claims.Add(new Claim(PolyBucket.Api.Features.Authentication.Impersonation.ImpersonationClaims.ImpersonatorSubject, impersonatorId));
            claims.Add(new Claim(PolyBucket.Api.Features.Authentication.Impersonation.ImpersonationClaims.ImpersonatorName, "root"));
        }

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
