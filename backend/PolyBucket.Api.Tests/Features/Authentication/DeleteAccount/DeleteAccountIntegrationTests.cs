using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Authentication.DeleteAccount.Domain;
using PolyBucket.Database.Entities.Authentication;
using TwoFactorAuthEntity = PolyBucket.Database.Entities.Authentication.TwoFactorAuth;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.DeleteAccount;

[Collection("TestCollection")]
public class DeleteAccountIntegrationTests : BaseIntegrationTest
{
    public DeleteAccountIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, delete account returns Unauthorized.")]
    public async Task DeleteAccount_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/account/delete", new DeleteAccountRequest { Password = "TestPassword123!" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks delete permission, delete account returns Forbidden.")]
    public async Task DeleteAccount_NoPermission_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.RemovePermissionAsync(DbContext, "User", PermissionConstants.USER_DELETE_ACCOUNT);
        var user = await CreateTestUser("delete-noperm@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/account/delete", new DeleteAccountRequest { Password = "TestPassword123!" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller is the only administrator, delete account returns BadRequest.")]
    public async Task DeleteAccount_LastAdmin_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("delete-last-admin@test.com");
        var admin = await AuthHostSupport.EnsureRoleAsync(DbContext, "Admin", 1000);
        await AuthHostSupport.AssignPrimaryRoleAsync(DbContext, user.Id, admin);
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/account/delete", new DeleteAccountRequest { Password = "TestPassword123!" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthHostSupport.ReadMessageAsync(response)).ShouldContain("only administrator");
    }

    [Fact(DisplayName = "When two-factor authentication is on and no code is sent, delete account returns BadRequest.")]
    public async Task DeleteAccount_TwoFactorRequired_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("delete-2fa@test.com");
        DbContext.TwoFactorAuths.Add(new TwoFactorAuthEntity
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SecretKey = "SECRET",
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
            CreatedById = user.Id,
            UpdatedById = user.Id
        });
        await DbContext.SaveChangesAsync();
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/account/delete", new DeleteAccountRequest { Password = "TestPassword123!" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthHostSupport.ReadMessageAsync(response)).ShouldContain("Two-factor authentication code is required");
        DbContext.ChangeTracker.Clear();
        (await DbContext.Users.AsNoTracking().FirstAsync(item => item.Id == user.Id)).CanLogin.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the caller is impersonating, delete account returns Forbidden.")]
    public async Task DeleteAccount_WhileImpersonating_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("delete-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/account/delete", new DeleteAccountRequest { Password = "TestPassword123!" });

        // Assert
        await AuthHostSupport.AssertImpersonationBlockedAsync(response);
    }
}
