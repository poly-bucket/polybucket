using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ApiManagement.Domain;

namespace PolyBucket.Api.Features.ApiManagement.Authentication;

public class ApiKeyAuthenticationHandler(
    IOptionsMonitor<ApiKeyAuthenticationOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IApiKeyValidator validator,
    IApiKeyPolicyService policyService) : AuthenticationHandler<ApiKeyAuthenticationOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var credential = ResolveCredential();
        if (string.IsNullOrWhiteSpace(credential))
        {
            return AuthenticateResult.NoResult();
        }

        if (!ApiKeyCredentialParser.TryParse(credential, out var publicKey, out var secret))
        {
            return AuthenticateResult.Fail("Invalid API key format.");
        }

        var apiKey = await validator.ValidateAsync(publicKey, secret, Context.RequestAborted);
        if (apiKey == null)
        {
            return AuthenticateResult.Fail("Invalid API key.");
        }

        var policy = await policyService.GetPolicyAsync(Context.RequestAborted);
        var tier = await policyService.ResolveOwnerTierAsync(apiKey.UserId, Context.RequestAborted);
        var effectivePermissions = policyService.GetEffectivePermissions(policy, tier, apiKey);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, apiKey.UserId.ToString()),
            new(ApiKeyAuthenticationDefaults.ApiKeyIdClaimType, apiKey.Id.ToString()),
            new(ApiKeyAuthenticationDefaults.RateLimitPerHourClaimType, apiKey.RateLimitPerHour.ToString()),
            new(ApiKeyAuthenticationDefaults.RateLimitPerDayClaimType, apiKey.RateLimitPerDay.ToString()),
            new(ClaimTypes.AuthenticationMethod, ApiKeyAuthenticationDefaults.AuthenticationScheme)
        };

        foreach (var permission in effectivePermissions.Distinct(StringComparer.Ordinal))
        {
            claims.Add(new Claim(ApiKeyAuthenticationDefaults.PermissionClaimType, permission));
        }

        if (effectivePermissions.Contains(PermissionConstants.API_READ_ACCESS, StringComparer.Ordinal))
        {
            claims.Add(new Claim(ClaimTypes.Role, "api_reader"));
        }

        if (effectivePermissions.Contains(PermissionConstants.API_WRITE_ACCESS, StringComparer.Ordinal))
        {
            claims.Add(new Claim(ClaimTypes.Role, "api_writer"));
        }

        var identity = new ClaimsIdentity(claims, ApiKeyAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, ApiKeyAuthenticationDefaults.AuthenticationScheme);
        return AuthenticateResult.Success(ticket);
    }

    private string? ResolveCredential()
    {
        if (Request.Headers.TryGetValue("X-API-Key", out var headerValues))
        {
            var header = headerValues.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(header))
            {
                return header;
            }
        }

        if (Request.Headers.TryGetValue("Authorization", out var authorizationValues))
        {
            return authorizationValues.FirstOrDefault();
        }

        return null;
    }
}