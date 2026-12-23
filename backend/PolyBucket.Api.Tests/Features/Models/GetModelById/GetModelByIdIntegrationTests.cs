using System.Net;
using System.Net.Http.Headers;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelById;

[Collection("TestCollection")]
public class GetModelByIdIntegrationTests : BaseIntegrationTest
{
    public GetModelByIdIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When an anonymous caller requests a public model, get model by id returns Ok.")]
    public async Task GetModel_AnonymousPublic_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await PublicModel(owner.Id, "Public boat");
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldContain("Public boat");
    }

    [Fact(DisplayName = "When an anonymous caller requests a private model, get model by id returns Forbidden.")]
    public async Task GetModel_AnonymousPrivate_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an anonymous caller requests an unlisted model, get model by id returns Forbidden.")]
    public async Task GetModel_AnonymousUnlisted_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Unlisted;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the owner requests a private model, get model by id returns Ok.")]
    public async Task GetModel_OwnerPrivate_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel("Owner private", "desc", owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Owner private");
    }

    [Fact(DisplayName = "When a stranger requests a private model, get model by id returns Forbidden.")]
    public async Task GetModel_StrangerPrivate_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Private;
        await DbContext.SaveChangesAsync();
        var client = await ClientFor((await UserFactory.CreateTestUser()).Email);

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an admin requests a private model, get model by id returns Ok.")]
    public async Task GetModel_AdminPrivate_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel("Admin visible", "desc", owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        var admin = await UserFactory.CreateTestUser();
        var role = await AuthHostSupport.EnsureRoleAsync(DbContext, "Admin", 1000);
        await AuthHostSupport.AssignPrimaryRoleAsync(DbContext, admin.Id, role);
        var client = await ClientFor(admin.Email);

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Admin visible");
    }

    [Fact(DisplayName = "When the model is deleted, get model by id returns NotFound.")]
    public async Task GetModel_Deleted_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await PublicModel(owner.Id, "Gone");
        model.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the site is private, an anonymous get model by id returns 401 with the site access marker.")]
    public async Task GetModel_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await PublicModel(owner.Id, "Hidden site");
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    private async Task<PolyBucket.Database.Entities.Models.Model> PublicModel(Guid authorId, string name)
    {
        var model = await ModelFactory.CreateTestModel(name, "desc", authorId);
        model.Privacy = PrivacySettings.Public;
        model.IsPublic = true;
        await DbContext.SaveChangesAsync();
        return model;
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact(DisplayName = "When a public federated copy is fetched by id, the response includes peer provenance.")]
    public async Task GetModel_FederatedCopy_IncludesProvenance()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var peerId = Guid.NewGuid();
        const string remoteModelId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
        DbContext.FederatedInstances.Add(new FederatedInstance
        {
            Id = peerId,
            Name = "Detail peer",
            BaseUrl = "https://detail.peer.example",
            Status = FederationStatus.Active,
            IsEnabled = true,
            CreatedById = owner.Id,
            CreatedAt = DateTime.UtcNow
        });
        var model = await PublicModel(owner.Id, "Fed detail hull");
        model.IsFederated = true;
        model.RemoteInstanceId = peerId.ToString();
        model.RemoteModelId = remoteModelId;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}");
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        json.ShouldContain("Detail peer");
        json.ShouldContain($"https://detail.peer.example/models/{remoteModelId}");
    }
}
