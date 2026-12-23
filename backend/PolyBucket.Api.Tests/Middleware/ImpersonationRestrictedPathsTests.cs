using Microsoft.AspNetCore.Http;
using PolyBucket.Api.Middleware;
using Xunit;

namespace PolyBucket.Api.Tests.Middleware;

public class ImpersonationRestrictedPathsTests
{
    [Theory(DisplayName = "When the caller is impersonating, account security changes are restricted.")]
    [InlineData("POST", "/api/auth/account/delete")]
    [InlineData("POST", "/api/ChangePassword/change")]
    [InlineData("POST", "/api/auth/2fa/disable")]
    [InlineData("POST", "/api/auth/email-change")]
    [InlineData("POST", "/api/auth/account/sessions/revoke-all")]
    [InlineData("POST", "/api/auth/impersonation")]
    [InlineData("GET", "/api/auth/account/export")]
    [InlineData("GET", "/api/api-keys")]
    [InlineData("POST", "/api/api-keys")]
    [InlineData("DELETE", "/api/api-keys/550e8400-e29b-41d4-a716-446655440000")]
    [InlineData("POST", "/api/plugins/install")]
    [InlineData("DELETE", "/api/plugins/my-plugin")]
    [InlineData("POST", "/api/plugins/marketplace/some-plugin/install")]
    public void IsRestricted_SecurityMutations_ReturnsTrue(string method, string path)
    {
        // Arrange
        var requestPath = new PathString(path);

        // Act
        var restricted = ImpersonationRestrictedPaths.IsRestricted(method, requestPath);

        // Assert
        Assert.True(restricted);
    }

    [Theory(DisplayName = "When the caller is impersonating, ordinary site use and ending impersonation stay available.")]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("POST", "/api/auth/impersonation/stop")]
    [InlineData("GET", "/api/models")]
    [InlineData("POST", "/api/auth/logout")]
    public void IsRestricted_OrdinaryUse_ReturnsFalse(string method, string path)
    {
        // Arrange
        var requestPath = new PathString(path);

        // Act
        var restricted = ImpersonationRestrictedPaths.IsRestricted(method, requestPath);

        // Assert
        Assert.False(restricted);
    }
}
