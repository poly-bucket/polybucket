using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication;

[Collection("TestCollection")]
public class AuthStrictRateLimitIntegrationTests : BaseIntegrationTest
{
    public AuthStrictRateLimitIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the strict auth rate limit is exceeded, forgot password returns 429.")]
    public async Task ForgotPassword_ExceedingStrictLimit_Returns429()
    {
        await AssertStrictLimitAsync("/api/auth/forgot-password", new { email = "nobody@test.com" });
    }

    [Fact(DisplayName = "When the strict auth rate limit is exceeded, reset password returns 429.")]
    public async Task ResetPassword_ExceedingStrictLimit_Returns429()
    {
        await AssertStrictLimitAsync("/api/auth/reset-password", new
        {
            token = "token",
            newPassword = "NewPassword123!",
            confirmPassword = "NewPassword123!"
        });
    }

    [Fact(DisplayName = "When the strict auth rate limit is exceeded, recovery-code reset returns 429.")]
    public async Task RecoveryReset_ExceedingStrictLimit_Returns429()
    {
        await AssertStrictLimitAsync("/api/auth/recovery-code/reset-password", new
        {
            emailOrUsername = "nobody@test.com",
            recoveryCode = "AAAA-BBBB",
            newPassword = "NewPassword123!"
        });
    }

    [Fact(DisplayName = "When the strict auth rate limit is exceeded, resend verification returns 429.")]
    public async Task ResendVerification_ExceedingStrictLimit_Returns429()
    {
        await AssertStrictLimitAsync("/api/auth/verify-email/resend", new { email = "nobody@test.com" });
    }

    [Fact(DisplayName = "When the strict auth rate limit is exceeded, register returns 429.")]
    public async Task Register_ExceedingStrictLimit_Returns429()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.EnsureSystemSetupAsync(DbContext);
        var setup = await DbContext.SystemSetups.FirstAsync();
        setup.AllowUserRegistration = true;
        await DbContext.SaveChangesAsync();

        await AssertStrictLimitAsync("/api/auth/register", new
        {
            email = "rate-register@test.com",
            username = "rateregister",
            password = "Password123!",
            confirmPassword = "Password123!"
        }, reset: false);
    }

    private async Task AssertStrictLimitAsync(string path, object body, bool reset = true)
    {
        if (reset)
        {
            await ResetStateAsync();
        }

        Environment.SetEnvironmentVariable("POLYBUCKET_FORCE_RATE_LIMIT", "true");
        Environment.SetEnvironmentVariable("RateLimiting__Enabled", "true");
        Environment.SetEnvironmentVariable("RateLimiting__AuthStrict__PermitLimit", "2");
        Environment.SetEnvironmentVariable("RateLimiting__AuthStrict__WindowSeconds", "60");
        try
        {
            await using var limitedFactory = Factory.WithWebHostBuilder(_ => { });
            var client = limitedFactory.CreateClient();

            // Act
            var first = await client.PostAsJsonAsync(path, body);
            var second = await client.PostAsJsonAsync(path, body);
            var third = await client.PostAsJsonAsync(path, body);

            // Assert
            first.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
            second.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
            third.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            third.Headers.Contains("Retry-After").ShouldBeTrue();
        }
        finally
        {
            Environment.SetEnvironmentVariable("POLYBUCKET_FORCE_RATE_LIMIT", null);
            Environment.SetEnvironmentVariable("RateLimiting__Enabled", null);
            Environment.SetEnvironmentVariable("RateLimiting__AuthStrict__PermitLimit", null);
            Environment.SetEnvironmentVariable("RateLimiting__AuthStrict__WindowSeconds", null);
        }
    }
}
