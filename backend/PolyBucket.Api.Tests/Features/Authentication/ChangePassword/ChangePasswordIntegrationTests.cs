using System.Net;
using System.Net.Http.Json;
using PolyBucket.Api.Features.Authentication.ChangePassword.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.ChangePassword;

[Collection("TestCollection")]
public class ChangePasswordIntegrationTests : BaseIntegrationTest
{
    public ChangePasswordIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, change password returns Unauthorized.")]
    public async Task ChangePassword_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/ChangePassword/change", new ChangePasswordCommand
        {
            CurrentPassword = "TestPassword123!",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the current password is wrong, change password returns BadRequest.")]
    public async Task ChangePassword_WrongPassword_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("change-wrong@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsJsonAsync("/api/ChangePassword/change", new ChangePasswordCommand
        {
            CurrentPassword = "WrongPassword123!",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthHostSupport.ReadMessageAsync(response)).ShouldContain("incorrect");
    }

    [Fact(DisplayName = "When the password change succeeds, the new password can sign in.")]
    public async Task ChangePassword_Success_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("change-ok@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.PostAsJsonAsync("/api/ChangePassword/change", new ChangePasswordCommand
        {
            CurrentPassword = "TestPassword123!",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var login = await GetAuthToken(user.Email, "NewPassword123!");
        login.ShouldNotBeNullOrEmpty();
    }

    [Fact(DisplayName = "When the caller is impersonating, change password returns Forbidden.")]
    public async Task ChangePassword_WhileImpersonating_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("change-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.PostAsJsonAsync("/api/ChangePassword/change", new ChangePasswordCommand
        {
            CurrentPassword = "TestPassword123!",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        });

        // Assert
        await AuthHostSupport.AssertImpersonationBlockedAsync(response);
    }
}
