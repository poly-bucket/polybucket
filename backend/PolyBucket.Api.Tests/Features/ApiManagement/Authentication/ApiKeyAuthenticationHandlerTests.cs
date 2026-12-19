using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using PolyBucket.Api.Features.ApiManagement.Domain;
using PolyBucket.Database.Entities.ApiManagement;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.Authentication;

public class ApiKeyAuthenticationHandlerTests
{
    [Fact(DisplayName = "When write scope is above user ceiling, authentication omits write permissions.")]
    public async Task Authenticate_WriteScopeFiltered_RemovesModelCreate()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var apiKey = new ApiKey
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Key = "test",
            Scopes = ["models.write"],
            Permissions =
            [
                PermissionConstants.API_WRITE_ACCESS,
                PermissionConstants.MODEL_CREATE,
                PermissionConstants.MODEL_UPLOAD_FILES
            ],
            RateLimitPerHour = 1000,
            RateLimitPerDay = 10000,
            IsActive = true
        };

        var policy = ApiKeyPolicyDefaults.Create();
        policy.Ceilings[nameof(ApiKeyOwnerRoleTier.User)].Scopes = ["catalog.read"];
        policy.Ceilings[nameof(ApiKeyOwnerRoleTier.User)].MaxAuthLevel = ApiKeyAuthLevel.Read;

        var policyService = new Mock<IApiKeyPolicyService>();
        policyService.Setup(s => s.GetPolicyAsync(It.IsAny<CancellationToken>())).ReturnsAsync(policy);
        policyService.Setup(s => s.ResolveOwnerTierAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiKeyOwnerRoleTier.User);
        policyService.Setup(s => s.GetEffectivePermissions(policy, ApiKeyOwnerRoleTier.User, apiKey))
            .Returns([]);

        var validator = new Mock<IApiKeyValidator>();
        validator.Setup(v => v.ValidateAsync("test", "secret", It.IsAny<CancellationToken>())).ReturnsAsync(apiKey);

        var options = Options.Create(new ApiKeyAuthenticationOptions());
        var handler = new ApiKeyAuthenticationHandler(
            new OptionsMonitorStub(options.Value),
            NullLoggerFactory.Instance,
            UrlEncoder.Default,
            validator.Object,
            policyService.Object);

        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer pb_test.secret";
        await handler.InitializeAsync(
            new AuthenticationScheme(ApiKeyAuthenticationDefaults.AuthenticationScheme, null, typeof(ApiKeyAuthenticationHandler)),
            context);

        // Act
        var result = await handler.AuthenticateAsync();

        // Assert
        result.Succeeded.ShouldBeTrue();
        var permissionClaims = result.Principal!.FindAll(ApiKeyAuthenticationDefaults.PermissionClaimType).Select(c => c.Value).ToList();
        permissionClaims.ShouldNotContain(PermissionConstants.MODEL_CREATE);
    }

    private sealed class OptionsMonitorStub(ApiKeyAuthenticationOptions current) : IOptionsMonitor<ApiKeyAuthenticationOptions>
    {
        public ApiKeyAuthenticationOptions CurrentValue => current;
        public ApiKeyAuthenticationOptions Get(string? name) => current;
        public IDisposable? OnChange(Action<ApiKeyAuthenticationOptions, string?> listener) => null;
    }
}