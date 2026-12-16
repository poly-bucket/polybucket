using System.Net;
using System.Net.Http.Headers;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserById;

[Collection("TestCollection")]
public class GetUserByIdIntegrationTests : BaseIntegrationTest
{
    public GetUserByIdIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When get user by id has no token, the API returns 401.")]
    public async Task GetUserById_NoToken_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("byid-auth@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{user.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the user id does not exist, the API returns 404.")]
    public async Task GetUserById_UnknownUser_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("byid-missing@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When an authenticated caller loads a user, the response has no password hash.")]
    public async Task GetUserById_Authenticated_OmitsPasswordHash()
    {
        // Arrange
        await ResetStateAsync();
        var caller = await CreateTestUser("byid-caller@test.com");
        var target = await CreateTestUser("byid-target@test.com");
        var client = await ClientFor(caller.Email);

        // Act
        var response = await client.GetAsync($"/api/users/{target.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain(target.Username);
        body.ShouldNotContain("passwordHash");
        body.ShouldNotContain(target.PasswordHash);
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
