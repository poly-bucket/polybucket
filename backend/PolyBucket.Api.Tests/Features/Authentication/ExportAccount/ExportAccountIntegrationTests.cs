using System.Net;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.ExportAccount;

[Collection("TestCollection")]
public class ExportAccountIntegrationTests : BaseIntegrationTest
{
    public ExportAccountIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, export account returns Unauthorized.")]
    public async Task Export_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/auth/account/export");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the signed-in user exists, export omits password and secret fields.")]
    public async Task Export_Success_OmitsSecrets()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("export-secrets@test.com");
        var other = await CreateTestUser("export-other@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.GetAsync("/api/auth/account/export");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain(user.Email);
        body.ShouldNotContain(other.Email);
        body.ShouldNotContain("passwordHash", Case.Insensitive);
        body.ShouldNotContain("\"salt\"", Case.Insensitive);
        body.ShouldNotContain("recovery", Case.Insensitive);
        body.ShouldNotContain("secretKey", Case.Insensitive);
    }

    [Fact(DisplayName = "When the token names a missing user, export account returns Unauthorized.")]
    public async Task Export_UnknownUser_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, TestJwtTokens.Create(Guid.NewGuid().ToString()));

        // Act
        var response = await client.GetAsync("/api/auth/account/export");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller is impersonating, export account returns Forbidden.")]
    public async Task Export_WhileImpersonating_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("export-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.GetAsync("/api/auth/account/export");

        // Assert
        await AuthHostSupport.AssertImpersonationBlockedAsync(response);
    }
}
