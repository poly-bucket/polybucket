using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Authentication.Services;
using PolyBucket.Database.Entities.Authentication;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Email;

[Collection("TestCollection")]
public class VerifyEmailIntegrationTests : BaseIntegrationTest
{
    public VerifyEmailIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the site is private, verify email stays on the auth allowlist.")]
    public async Task VerifyEmail_PrivateSite_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("verify-private@test.com");
        var tracked = await DbContext.Users.FirstAsync(item => item.Id == user.Id);
        tracked.EmailVerifiedAt = null;
        var raw = "verify-raw-token";
        DbContext.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            Id = Guid.NewGuid(),
            Token = TokenHasher.Hash(raw),
            Email = user.Email,
            UserId = user.Id,
            Purpose = EmailVerificationPurpose.VerifyAddress,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = "127.0.0.1"
        });
        await DbContext.SaveChangesAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, allowed: false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/verify-email", new { token = raw, email = user.Email });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        AuthHostSupport.AssertNoPrivateSiteMarker(response);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Users.AsNoTracking().FirstAsync(item => item.Id == user.Id)).EmailVerifiedAt.ShouldNotBeNull();
    }
}

[Collection("TestCollection")]
public class ResendVerificationEmailIntegrationTests : BaseIntegrationTest
{
    public ResendVerificationEmailIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the user is already verified, resend verification returns Accepted and stores no token.")]
    public async Task Resend_VerifiedUser_Returns202()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("resend-verified@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/verify-email/resend", new { email = user.Email });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        (await DbContext.EmailVerificationTokens.CountAsync(item => item.Email == user.Email)).ShouldBe(0);
    }
}

[Collection("TestCollection")]
public class RequestEmailChangeIntegrationTests : BaseIntegrationTest
{
    public RequestEmailChangeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, request email change returns Unauthorized.")]
    public async Task RequestEmailChange_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/email-change", new
        {
            newEmail = "next@test.com",
            currentPassword = "TestPassword123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the current password is wrong, request email change returns Unauthorized.")]
    public async Task RequestEmailChange_WrongPassword_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("email-change-wrong@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/email-change", new
        {
            newEmail = "next@test.com",
            currentPassword = "WrongPassword123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller is impersonating, request email change returns Forbidden.")]
    public async Task RequestEmailChange_WhileImpersonating_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("email-change-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/email-change", new
        {
            newEmail = "next@test.com",
            currentPassword = "TestPassword123!"
        });

        // Assert
        await AuthHostSupport.AssertImpersonationBlockedAsync(response);
    }
}
