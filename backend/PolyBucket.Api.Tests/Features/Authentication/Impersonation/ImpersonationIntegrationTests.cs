using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using PolyBucket.Api;
using PolyBucket.Api.Features.Authentication.Me.Domain;
using PolyBucket.Api.Features.Authentication.StartImpersonation.Http;
using PolyBucket.Api.Features.Authentication.StopImpersonation.Http;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Impersonation;

[Collection("TestCollection")]
public class StartImpersonationIntegrationTests : BaseIntegrationTest
{
    public StartImpersonationIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When impersonation is disabled, start impersonation returns NotFound.")]
    public async Task Start_Disabled_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateAdminAsync("impersonate-disabled@test.com");
        var target = await CreateTestUser("impersonate-disabled-target@test.com");
        var token = await GetAuthToken(admin.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/impersonation", new StartImpersonationRequest { UserId = target.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a non-administrator starts impersonation, the response is Forbidden.")]
    public async Task Start_NonAdmin_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("impersonate-plain@test.com");
        var target = await CreateTestUser("impersonate-plain-target@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        await using var enabled = CreateEnabledFactory();
        var client = enabled.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/impersonation", new StartImpersonationRequest { UserId = target.Id });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an administrator starts impersonation, me returns the viewed user and stop restores the administrator.")]
    public async Task Start_ThenMe_ThenStop_ReturnsAdministrator()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateAdminAsync("impersonate-admin@test.com");
        var target = await CreateTestUser("impersonate-target@test.com");
        var token = await GetAuthToken(admin.Email, "TestPassword123!");
        await using var enabled = CreateEnabledFactory();
        var client = enabled.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var started = await client.PostAsJsonAsync("/api/auth/impersonation", new StartImpersonationRequest { UserId = target.Id });
        var session = await started.Content.ReadFromJsonAsync<StartImpersonationResponseDto>(JsonOptions);
        AuthHostSupport.SetBearer(client, session!.AccessToken);
        var me = await client.GetFromJsonAsync<MeResponse>("/api/auth/me", JsonOptions);
        var blocked = await client.PostAsJsonAsync("/api/auth/impersonation", new StartImpersonationRequest { UserId = target.Id });
        var stopped = await client.PostAsync("/api/auth/impersonation/stop", null);
        var restored = await stopped.Content.ReadFromJsonAsync<StopImpersonationResponseDto>(JsonOptions);

        // Assert
        started.StatusCode.ShouldBe(HttpStatusCode.OK);
        me.ShouldNotBeNull();
        me!.Id.ShouldBe(target.Id.ToString());
        me.IsImpersonating.ShouldBeTrue();
        me.ImpersonatorUserId.ShouldBe(admin.Id.ToString());
        await AuthHostSupport.AssertImpersonationBlockedAsync(blocked);
        stopped.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(restored!.AccessToken);
        jwt.Claims.ShouldContain(claim => claim.Type == "sub" && claim.Value == admin.Id.ToString());
    }

    [Fact(DisplayName = "When the impersonator is no longer an administrator, stop impersonation returns Forbidden.")]
    public async Task Stop_ImpersonatorLostAdmin_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var admin = await CreateAdminAsync("impersonate-lost@test.com");
        var target = await CreateTestUser("impersonate-lost-target@test.com");
        var userRole = await AuthHostSupport.EnsureRoleAsync(DbContext, "User", 100);
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(target.Id, admin.Id, "User"));
        await AuthHostSupport.AssignPrimaryRoleAsync(DbContext, admin.Id, userRole);

        // Act
        var response = await client.PostAsync("/api/auth/impersonation/stop", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<PolyBucket.Database.Entities.Models.User> CreateAdminAsync(string email)
    {
        var user = await CreateTestUser(email);
        var admin = await AuthHostSupport.EnsureRoleAsync(DbContext, "Admin", 1000);
        await AuthHostSupport.AssignPrimaryRoleAsync(DbContext, user.Id, admin);
        return user;
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private WebApplicationFactory<Program> CreateEnabledFactory()
    {
        return Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppSettings:Impersonation:Enabled"] = "true"
                });
            });
        });
    }
}
