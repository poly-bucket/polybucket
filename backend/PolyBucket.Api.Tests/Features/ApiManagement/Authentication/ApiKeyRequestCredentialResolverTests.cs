using Microsoft.AspNetCore.Http;
using PolyBucket.Api.Features.ApiManagement.Authentication;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ApiManagement.Authentication;

public class ApiKeyRequestCredentialResolverTests
{
    [Fact(DisplayName = "When the request has no auth headers, HasApiKeyCredential is false.")]
    public void HasApiKeyCredential_NoHeaders_ReturnsFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();

        // Act
        var result = ApiKeyRequestCredentialResolver.HasApiKeyCredential(context.Request);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "When Authorization carries a JWT Bearer token, HasApiKeyCredential is false.")]
    public void HasApiKeyCredential_JwtBearer_ReturnsFalse()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer eyJhbGciOiJIUzI1NiJ9.test";

        // Act
        var result = ApiKeyRequestCredentialResolver.HasApiKeyCredential(context.Request);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "When X-API-Key is set, HasApiKeyCredential is true.")]
    public void HasApiKeyCredential_XApiKey_ReturnsTrue()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-API-Key"] = "pb_abc.secret";

        // Act
        var result = ApiKeyRequestCredentialResolver.HasApiKeyCredential(context.Request);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "When Authorization carries a pb_ Bearer token, HasApiKeyCredential is true.")]
    public void HasApiKeyCredential_ApiKeyBearer_ReturnsTrue()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer pb_public.secretpart";

        // Act
        var result = ApiKeyRequestCredentialResolver.HasApiKeyCredential(context.Request);

        // Assert
        result.ShouldBeTrue();
    }
}