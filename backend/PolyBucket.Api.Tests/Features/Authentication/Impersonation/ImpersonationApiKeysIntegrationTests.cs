using System.Net;
using PolyBucket.Api.Middleware;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Authentication.Impersonation;

[Collection("TestCollection")]
public class ImpersonationApiKeysIntegrationTests : BaseIntegrationTest
{
    public ImpersonationApiKeysIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is impersonating, listing API keys returns Forbidden.")]
    public async Task ApiKeys_ListWhileImpersonating_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var target = await CreateTestUser("impersonate-apikeys@test.com");
        var client = Factory.CreateClient();
        AuthHostSupport.SetBearer(client, AuthHostSupport.ImpersonationToken(target.Id, Guid.NewGuid(), "User"));

        // Act
        var response = await client.GetAsync("/api/api-keys");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain(ImpersonationGuardMiddleware.BlockedMessage);
    }
}