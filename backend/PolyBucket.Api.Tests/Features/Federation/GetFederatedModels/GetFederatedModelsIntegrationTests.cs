using System.Net;
using PolyBucket.Api.Features.Federation.GetFederatedModels.Http;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetFederatedModels;

[Collection("TestCollection")]
public class GetFederatedModelsIntegrationTests : FederationIntegrationTest
{
    public GetFederatedModelsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, GET /api/federation/models returns Unauthorized.")]
    public async Task GetModels_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);

        // Act
        var response = await Factory.CreateClient().GetAsync("/api/federation/models");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, GET federated models returns Forbidden.")]
    public async Task GetModels_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await UserClient("fed-models-user@test.com");

        // Act
        var response = await client.GetAsync("/api/federation/models");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, GET federated models omits local models.")]
    public async Task GetModels_FederationOff_OmitsLocal()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var author = await CreateTestUser("fed-models-author@test.com", Password);
        await SeedCatalogModelAsync(author, "Local Gear", true, false, DateTime.UtcNow);
        await SeedCatalogModelAsync(author, "Remote Gear", true, true, DateTime.UtcNow, remoteInstanceId: "peer-1");
        using var client = await AdminClient("fed-models-admin@test.com");

        // Act
        var response = await client.GetAsync("/api/federation/models");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await ReadAsync<List<FederatedModelDto>>(response);
        body.Select(model => model.Name).ShouldBe(["Remote Gear"]);
    }

    [Fact(DisplayName = "When page is zero, the X-Page header keeps 0 and the body uses the clamped page.")]
    public async Task GetModels_PageZero_KeepsHeaderAndClampsBody()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var author = await CreateTestUser("fed-models-page@test.com", Password);
        await SeedCatalogModelAsync(author, "Older", true, true, DateTime.UtcNow.AddHours(-2), remoteInstanceId: "peer-1");
        await SeedCatalogModelAsync(author, "Newer", true, true, DateTime.UtcNow, remoteInstanceId: "peer-1");
        using var client = await AdminClient("fed-models-page-admin@test.com");

        // Act
        var response = await client.GetAsync("/api/federation/models?page=0&pageSize=1");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.GetValues("X-Page").Single().ShouldBe("0");
        response.Headers.GetValues("X-Page-Size").Single().ShouldBe("1");
        response.Headers.GetValues("X-Total-Count").Single().ShouldBe("2");
        var body = await ReadAsync<List<FederatedModelDto>>(response);
        body.Select(model => model.Name).ShouldBe(["Newer"]);
    }
}
