using System.Net;
using System.Net.Http.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.RecoveryCodes;

[Collection("TestCollection")]
public class GetPendingRecoveryCodesDisplayIntegrationTests : BaseIntegrationTest
{
    public GetPendingRecoveryCodesDisplayIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, pending recovery codes return Unauthorized.")]
    public async Task Pending_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/auth/recovery-codes/pending-display");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a normal user asks for pending recovery codes, the response is NotFound.")]
    public async Task Pending_NormalUser_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("pending-user@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var response = await client.GetAsync("/api/auth/recovery-codes/pending-display");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}

[Collection("TestCollection")]
public class AcknowledgeRecoveryCodesIntegrationTests : BaseIntegrationTest
{
    public AcknowledgeRecoveryCodesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, acknowledge recovery codes returns Unauthorized.")]
    public async Task Acknowledge_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/auth/recovery-codes/acknowledge", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the user acknowledges recovery codes, the next pending display returns NotFound.")]
    public async Task Acknowledge_ThenPending_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("ack-user@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var acknowledge = await client.PostAsync("/api/auth/recovery-codes/acknowledge", null);
        var pending = await client.GetAsync("/api/auth/recovery-codes/pending-display");

        // Assert
        acknowledge.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        pending.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the caller is impersonating, acknowledge recovery codes returns Forbidden.")]
    public async Task Acknowledge_WhileImpersonating_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("ack-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.PostAsync("/api/auth/recovery-codes/acknowledge", null);

        // Assert
        await AuthHostSupport.AssertImpersonationBlockedAsync(response);
    }
}

[Collection("TestCollection")]
public class RegenerateRecoveryCodesIntegrationTests : BaseIntegrationTest
{
    public RegenerateRecoveryCodesIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, regenerate recovery codes returns Unauthorized.")]
    public async Task Regenerate_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/auth/recovery-codes/regenerate", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When recovery codes are regenerated, the new code can reset the password and pending display stays empty.")]
    public async Task Regenerate_NewCodeResetsPassword()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("regen-user@test.com");
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, token);

        // Act
        var regenerated = await client.PostAsync("/api/auth/recovery-codes/regenerate", null);
        var pending = await client.GetAsync("/api/auth/recovery-codes/pending-display");
        var body = await regenerated.Content.ReadFromJsonAsync<PolyBucket.Api.Features.Authentication.RecoveryCodes.RegenerateRecoveryCodes.Domain.RegenerateRecoveryCodesResponse>();
        client.DefaultRequestHeaders.Authorization = null;
        var reset = await client.PostAsJsonAsync("/api/auth/recovery-code/reset-password", new
        {
            emailOrUsername = user.Email,
            recoveryCode = body!.RecoveryCodes[0],
            newPassword = "NewPassword123!"
        });

        // Assert
        regenerated.StatusCode.ShouldBe(HttpStatusCode.OK);
        pending.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        body.RecoveryCodes.Count.ShouldBeGreaterThan(0);
        reset.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the caller is impersonating, regenerate recovery codes returns Forbidden.")]
    public async Task Regenerate_WhileImpersonating_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("regen-impersonate@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(user.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.PostAsync("/api/auth/recovery-codes/regenerate", null);

        // Assert
        await AuthHostSupport.AssertImpersonationBlockedAsync(response);
    }
}
