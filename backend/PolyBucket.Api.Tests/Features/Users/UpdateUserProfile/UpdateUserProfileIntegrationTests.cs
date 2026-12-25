using System.Net;
using System.Text.Json;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.UpdateUserProfile;

[Collection("TestCollection")]
public class UpdateUserProfileIntegrationTests : BaseIntegrationTest
{
    public UpdateUserProfileIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When update profile has no token, the API returns 401.")]
    public async Task UpdateUserProfile_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PutAsJsonAsync("/api/users/profile/update", new { isProfilePublic = false });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the profile user no longer exists, update profile returns 401.")]
    public async Task UpdateUserProfile_MissingUser_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("profile-missing@test.com");
        var client = await ClientFor(user.Email);
        DbContext.Users.Remove(user);
        await DbContext.SaveChangesAsync();

        // Act
        var response = await client.PutAsJsonAsync("/api/users/profile/update", new { isProfilePublic = true });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the profile is updated, the public flag and website are stored and returned.")]
    public async Task UpdateUserProfile_Valid_PersistsAndReadsBack()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("profile-update@test.com");
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.PutAsJsonAsync("/api/users/profile/update", new
        {
            isProfilePublic = false,
            websiteUrl = "https://example.test",
            showEmail = false,
            showLastLogin = false,
            showStatistics = true
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Users.AsNoTracking().SingleAsync(item => item.Id == user.Id);
        stored.IsProfilePublic.ShouldBeFalse();
        stored.WebsiteUrl.ShouldBe("https://example.test");
        stored.PasswordHash.ShouldBe(user.PasswordHash);
        var profile = await client.GetAsync($"/api/users/profile/by-username/{user.Username}");
        var body = await profile.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        document.RootElement.GetProperty("isProfilePublic").GetBoolean().ShouldBeFalse();
        body.ShouldContain("https://example.test");
        body.ShouldNotContain(user.PasswordHash);
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
