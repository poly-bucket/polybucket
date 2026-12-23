using System.Net;
using System.Text.Json;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.ModelModeration;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModels;

[Collection("TestCollection")]
public class GetModelsIntegrationTests : BaseIntegrationTest
{
    public GetModelsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When listing models, only public models with no row or an approved row are returned.")]
    public async Task GetModels_Visibility_OmitsHiddenModels()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        await Visible(owner.Id, "Open hull");
        var approved = await Visible(owner.Id, "Approved hull");
        await Moderation(approved.Id, ModelModerationStatus.Approved);
        var pending = await Visible(owner.Id, "Pending hull");
        await Moderation(pending.Id, ModelModerationStatus.Pending);
        var rejected = await Visible(owner.Id, "Rejected hull");
        await Moderation(rejected.Id, ModelModerationStatus.Rejected);
        var privateModel = await ModelFactory.CreateTestModel("Private hull", "desc", owner.Id);
        privateModel.Privacy = PrivacySettings.Private;
        privateModel.IsPublic = false;
        var unlisted = await ModelFactory.CreateTestModel("Unlisted hull", "desc", owner.Id);
        unlisted.Privacy = PrivacySettings.Unlisted;
        unlisted.IsPublic = false;
        var deleted = await Visible(owner.Id, "Deleted hull");
        deleted.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/models?page=1&take=50");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldContain("Open hull");
        json.ShouldContain("Approved hull");
        json.ShouldNotContain("Pending hull");
        json.ShouldNotContain("Rejected hull");
        json.ShouldNotContain("Private hull");
        json.ShouldNotContain("Unlisted hull");
        json.ShouldNotContain("Deleted hull");
    }

    [Fact(DisplayName = "When paging the model list, page 2 does not repeat page 1.")]
    public async Task GetModels_PageTwo_DoesNotRepeatPageOne()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var older = await Visible(owner.Id, "Older hull");
        var newer = await Visible(owner.Id, "Newer hull");
        older.CreatedAt = DateTime.UtcNow.AddDays(-2);
        newer.CreatedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var first = await client.GetAsync("/api/models?page=1&take=1");
        var second = await client.GetAsync("/api/models?page=2&take=1");

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        var firstName = FirstName(await first.Content.ReadAsStringAsync());
        var secondName = FirstName(await second.Content.ReadAsStringAsync());
        firstName.ShouldBe("Newer hull");
        secondName.ShouldBe("Older hull");
    }

    [Fact(DisplayName = "When the site is private, an anonymous model list returns 401 with the site access marker.")]
    public async Task GetModels_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/models");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    private async Task<PolyBucket.Database.Entities.Models.Model> Visible(Guid authorId, string name)
    {
        var model = await ModelFactory.CreateTestModel(name, "desc", authorId);
        model.Privacy = PrivacySettings.Public;
        model.IsPublic = true;
        await DbContext.SaveChangesAsync();
        return model;
    }

    private async Task Moderation(Guid modelId, ModelModerationStatus status)
    {
        DbContext.ModelModerationRecords.Add(new ModelModerationRecord
        {
            Id = Guid.NewGuid(),
            ModelId = modelId,
            Status = status,
            SubmittedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();
    }

    private static string FirstName(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("models")[0].GetProperty("name").GetString()!;
    }

    [Fact(DisplayName = "When listing models, a public federated copy includes peer provenance.")]
    public async Task GetModels_FederatedCopy_IncludesProvenance()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var peerId = Guid.NewGuid();
        const string remoteModelId = "cccccccc-cccc-cccc-cccc-cccccccccccc";
        DbContext.FederatedInstances.Add(new FederatedInstance
        {
            Id = peerId,
            Name = "Browse peer",
            BaseUrl = "https://browse.peer.example",
            Status = FederationStatus.Active,
            IsEnabled = true,
            CreatedById = owner.Id,
            CreatedAt = DateTime.UtcNow
        });
        var model = await Visible(owner.Id, "Fed browse hull");
        model.IsFederated = true;
        model.RemoteInstanceId = peerId.ToString();
        model.RemoteModelId = remoteModelId;
        var hidden = await Visible(owner.Id, "Fed hidden hull");
        hidden.IsFederated = true;
        hidden.IsPublic = false;
        hidden.RemoteInstanceId = peerId.ToString();
        hidden.RemoteModelId = Guid.NewGuid().ToString();
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/models?page=1&take=50");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        json.ShouldContain("Fed browse hull");
        json.ShouldContain("Browse peer");
        json.ShouldContain($"https://browse.peer.example/models/{remoteModelId}");
        json.ShouldNotContain("Fed hidden hull");
    }
}
