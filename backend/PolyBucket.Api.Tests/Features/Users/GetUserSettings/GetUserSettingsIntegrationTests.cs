using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserSettings;

[Collection("TestCollection")]
public class GetUserSettingsIntegrationTests : BaseIntegrationTest
{
    public GetUserSettingsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When get settings has no token, the API returns 401.")]
    public async Task GetUserSettings_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/users/settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When settings do not exist, the first get creates the caller row.")]
    public async Task GetUserSettings_FirstGet_CreatesDefaultRow()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("settings-get@test.com");
        var client = await ClientFor(user.Email);

        // Act
        var response = await client.GetAsync("/api/users/settings");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Set<global::PolyBucket.Database.Entities.Users.UserSettings>().AsNoTracking()
            .SingleAsync(row => row.UserId == user.Id);
        stored.Language.ShouldBe("en");
        stored.Theme.ShouldBe("dark");
        stored.TimeZone.ShouldBe("UTC");
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
