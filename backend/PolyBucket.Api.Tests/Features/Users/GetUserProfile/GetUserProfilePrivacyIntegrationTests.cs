using System;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Users.GetUserProfile.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserProfile;

[Collection("TestCollection")]
public class GetUserProfilePrivacyIntegrationTests : BaseIntegrationTest
{
    public GetUserProfilePrivacyIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a profile is private, an anonymous caller receives a private profile stub.")]
    public async Task GetProfile_Private_Anonymous_ReturnsStub()
    {
        await ResetStateAsync();
        var target = await UserFactory.CreateTestUser("private-view@test.com");
        target.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();

        var response = await Factory.CreateClient().GetAsync($"/api/users/profile/by-username/{target.Username}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.TryGetProperty("message", out _).ShouldBeTrue();
        doc.RootElement.TryGetProperty("createdAt", out _).ShouldBeFalse();
    }

    [Fact(DisplayName = "When a profile is private, the owner receives a full profile.")]
    public async Task GetProfile_Private_Owner_ReturnsFullProfile()
    {
        await ResetStateAsync();
        var target = await UserFactory.CreateTestUser("private-owner@test.com");
        target.IsProfilePublic = false;
        await DbContext.SaveChangesAsync();

        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, target.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync($"/api/users/profile/by-username/{target.Username}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var profile = JsonSerializer.Deserialize<GetUserProfileResponse>(
            await response.Content.ReadAsStringAsync(),
            JsonOptions);
        profile.ShouldNotBeNull();
        profile!.CreatedAt.ShouldNotBe(default);
        profile.IsProfilePublic.ShouldBeFalse();
        profile.Email.ShouldBe(target.Email);
    }

    [Fact(DisplayName = "When show statistics is disabled, strangers do not receive counts.")]
    public async Task GetProfile_ShowStatisticsOff_Stranger_StatsHidden()
    {
        await ResetStateAsync();
        var target = await UserFactory.CreateTestUser("stats-hidden@test.com");
        target.ShowStatistics = false;
        await DbContext.SaveChangesAsync();

        var response = await Factory.CreateClient().GetAsync($"/api/users/profile/by-username/{target.Username}");
        var profile = JsonSerializer.Deserialize<GetUserProfileResponse>(
            await response.Content.ReadAsStringAsync(),
            JsonOptions);
        profile!.TotalModels.ShouldBeNull();
        profile.TotalFollowers.ShouldBeNull();
    }

    [Fact(DisplayName = "When show email is disabled, a stranger does not receive the email.")]
    public async Task GetProfile_ShowEmailOff_Stranger_EmailHidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await UserFactory.CreateTestUser("email-hidden@test.com");
        target.ShowEmail = false;
        target.IsProfilePublic = true;
        await DbContext.SaveChangesAsync();
        var stranger = await UserFactory.CreateTestUser("email-hidden-stranger@test.com");
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, stranger.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.GetAsync($"/api/users/profile/by-username/{target.Username}");

        // Assert
        var profile = JsonSerializer.Deserialize<GetUserProfileResponse>(
            await response.Content.ReadAsStringAsync(),
            JsonOptions);
        profile.ShouldNotBeNull();
        profile!.Email.ShouldBeNull();
    }

    [Fact(DisplayName = "When show last login is disabled, a stranger does not receive the last login.")]
    public async Task GetProfile_ShowLastLoginOff_Stranger_LastLoginHidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await UserFactory.CreateTestUser("login-hidden@test.com");
        target.ShowLastLogin = false;
        target.LastLoginAt = DateTime.UtcNow;
        target.IsProfilePublic = true;
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/users/profile/by-username/{target.Username}");

        // Assert
        var profile = JsonSerializer.Deserialize<GetUserProfileResponse>(
            await response.Content.ReadAsStringAsync(),
            JsonOptions);
        profile.ShouldNotBeNull();
        profile!.LastLoginAt.ShouldBeNull();
    }

    [Fact(DisplayName = "When a user is soft-deleted, profile by id returns 404.")]
    public async Task GetProfile_SoftDeleted_ById_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var target = await UserFactory.CreateTestUser("deleted-id@test.com");
        target.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/users/profile/{target.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When a user is soft-deleted, profile by username returns 404.")]
    public async Task GetProfile_SoftDeleted_ByUsername_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var target = await UserFactory.CreateTestUser("deleted-name@test.com");
        target.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/users/profile/by-username/{target.Username}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private static JsonSerializerOptions JsonOptions => new()
    {
        PropertyNameCaseInsensitive = true
    };
}