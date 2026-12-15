using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Authentication.SkipPasswordChange.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.SkipPasswordChange;

[Collection("TestCollection")]
public class SkipPasswordChangeIntegrationTests : BaseIntegrationTest
{
    public SkipPasswordChangeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, skip password change returns Unauthorized.")]
    public async Task Skip_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/ChangePassword/skip", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a signed-in user is not an administrator, skip password change returns Forbidden.")]
    public async Task Skip_NonAdmin_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("skip-user@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsync("/api/ChangePassword/skip", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an administrator is in first-time setup, skip password change returns Ok and marks setup configured.")]
    public async Task Skip_AdminDuringSetup_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.EnsureSystemSetupAsync(DbContext);
        var user = await CreateTestUser("skip-admin@test.com");
        var admin = await AuthHostSupport.EnsureRoleAsync(DbContext, "Admin", 1000);
        await AuthHostSupport.AssignPrimaryRoleAsync(DbContext, user.Id, admin);
        var tracked = await DbContext.Users.FirstAsync(item => item.Id == user.Id);
        tracked.HasCompletedFirstTimeSetup = false;
        await DbContext.SaveChangesAsync();
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsync("/api/ChangePassword/skip", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SkipPasswordChangeResponse>();
        body.ShouldNotBeNull();
        body!.Success.ShouldBeTrue();
        body.RequiresFirstTimeSetup.ShouldBeTrue();
        DbContext.ChangeTracker.Clear();
        (await DbContext.SystemSetups.AsNoTracking().FirstAsync()).IsAdminConfigured.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the caller is impersonating, skip password change returns Forbidden.")]
    public async Task Skip_WhileImpersonating_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("skip-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "Admin"));

        // Act
        var response = await client.PostAsync("/api/ChangePassword/skip", null);

        // Assert
        await AuthHostSupport.AssertImpersonationBlockedAsync(response);
    }
}
