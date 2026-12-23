using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Middleware;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Search.SearchModels;

[Collection("TestCollection")]
public class SearchModelsIntegrationTests : BaseIntegrationTest
{
    public SearchModelsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the site is public, an anonymous model search returns OK.")]
    public async Task SearchModels_PublicAnonymous_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search/models?query=test");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, an anonymous model search returns Unauthorized with the site access marker.")]
    public async Task SearchModels_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search/models?query=test");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    [Fact(DisplayName = "When the site is private, a signed-in caller can search models.")]
    public async Task SearchModels_PrivateSiteAuthenticated_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser();
        await SetPrivateSiteAsync();
        using var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, user.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.GetAsync("/api/search/models?query=test");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory(DisplayName = "When the query is blank, the page is 0, or the page size is out of range, model search returns the controller message.")]
    [InlineData("/api/search/models?query=%20%20", "Search query is required")]
    [InlineData("/api/search/models?query=test&page=0", "Page must be greater than 0")]
    [InlineData("/api/search/models?query=test&pageSize=0", "Page size must be between 1 and 100")]
    [InlineData("/api/search/models?query=test&pageSize=101", "Page size must be between 1 and 100")]
    public async Task SearchModels_InvalidInput_ReturnsControllerMessage(string url, string message)
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(url);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadMessageAsync(response)).ShouldBe(message);
    }

    [Fact(DisplayName = "When the model search query is missing, model search returns BadRequest.")]
    public async Task SearchModels_MissingQuery_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search/models");
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        body.ToLowerInvariant().ShouldContain("required");
    }

    [Fact(DisplayName = "When the page is past the end, model search returns no rows and keeps the count.")]
    public async Task SearchModels_PagePastEnd_KeepsCounts()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        AddModel(author, "Qxpage alpha");
        AddModel(author, "Qxpage beta");
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxpage&page=3&pageSize=1");

        // Assert
        result.Results.ShouldBeEmpty();
        result.Counts.Models.ShouldBe(2);
        result.TotalCount.ShouldBe(2);
        result.Type.ShouldBe(SearchType.Models);
    }

    [Fact(DisplayName = "When model search returns rows, the JSON omits password hashes.")]
    public async Task SearchModels_Response_OmitsSecrets()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        author.PasswordHash = "pb-search-user-secret-hash";
        var model = AddModel(author, "Qxsecret print");
        DbContext.Collections.Add(new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Qxsecret box",
            OwnerId = author.Id,
            Visibility = CollectionVisibility.Public,
            PasswordHash = "pb-search-collection-secret-hash",
            CreatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search/models?query=qxsecret");
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        json.ShouldContain("Qxsecret print");
        json.ShouldNotContain("Qxsecret box");
        json.ShouldNotContain("pb-search-user-secret-hash");
        json.ShouldNotContain("pb-search-collection-secret-hash");
        json.ShouldContain(model.Id.ToString());
    }

    [Fact(DisplayName = "When the query matches a user and a collection, model search returns models only.")]
    public async Task SearchModels_ReturnsModelsOnly()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        author.Username = "qxonlyuser";
        AddModel(author, "Qxonly print");
        DbContext.Collections.Add(new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Qxonly box",
            OwnerId = author.Id,
            Visibility = CollectionVisibility.Public,
            CreatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxonly");

        // Assert
        result.Type.ShouldBe(SearchType.Models);
        result.Counts.Users.ShouldBe(0);
        result.Counts.Collections.ShouldBe(0);
        result.Results.Select(r => r.Title).ShouldBe(new[] { "Qxonly print" });
        result.Results.ShouldAllBe(r => r.Type == SearchResultType.Model);
    }

    [Fact(DisplayName = "When a model is unlisted, rejected, deleted, or not public, model search omits it.")]
    public async Task SearchModels_HiddenModels_AreAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        AddModel(author, "Qxhide visible");
        AddModel(author, "Qxhide unlisted", PrivacySettings.Unlisted, isPublic: true);
        AddModel(author, "Qxhide flag", PrivacySettings.Public, isPublic: false);
        var deleted = AddModel(author, "Qxhide deleted");
        deleted.DeletedAt = DateTime.UtcNow;
        var rejected = AddModel(author, "Qxhide rejected");
        DbContext.ModelModerationRecords.Add(new ModelModerationRecord
        {
            Id = Guid.NewGuid(),
            ModelId = rejected.Id,
            Status = ModelModerationStatus.Rejected
        });
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxhide");

        // Assert
        result.Results.Select(r => r.Title).ShouldBe(new[] { "Qxhide visible" });
    }

    [Fact(DisplayName = "When a category is set, model search keeps the exact category and can sort by downloads.")]
    public async Task SearchModels_CategoryAndDownloadSort_Apply()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var low = AddModel(author, "Qxfilter low");
        low.Downloads = 1;
        low.Categories.Add(Category("Gadgets"));
        var high = AddModel(author, "Qxfilter high");
        high.Downloads = 40;
        high.Categories.Add(Category("Gadgets"));
        var other = AddModel(author, "Qxfilter spare");
        other.Downloads = 100;
        other.Categories.Add(Category("Tools"));
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxfilter&category=gadgets&sortBy=downloads&sortDescending=true");

        // Assert
        result.Results.Select(r => r.Title).ShouldBe(new[] { "Qxfilter high", "Qxfilter low" });
        result.Counts.Models.ShouldBe(2);
    }

    [Fact(DisplayName = "When a model has a stored thumbnail, model search returns the stable thumbnail path.")]
    public async Task SearchModels_StoredThumbnail_UsesStablePath()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var model = AddModel(author, "Qxthumb stored");
        model.ThumbnailUrl = "covers/widget.png";
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxthumb");

        // Assert
        result.Results.Single().ThumbnailUrl.ShouldBe(ModelCoverPath.StablePath(model.Id, "widget.png"));
    }

    [Fact(DisplayName = "When a model thumbnail is an absolute URL, model search keeps that URL.")]
    public async Task SearchModels_AbsoluteThumbnail_StaysUnchanged()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var model = AddModel(author, "Qxthumb absolute");
        model.ThumbnailUrl = "https://cdn.example/cover.png";
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxthumb");

        // Assert
        result.Results.Single().ThumbnailUrl.ShouldBe("https://cdn.example/cover.png");
    }

    [Fact(DisplayName = "When a model has no thumbnail, model search returns a null thumbnail URL.")]
    public async Task SearchModels_MissingThumbnail_IsNull()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        AddModel(author, "Qxthumb none");
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxthumb");

        // Assert
        result.Results.Single().ThumbnailUrl.ShouldBeNull();
    }

    private async Task<User> CreateAuthorAsync()
    {
        var author = await CreateTestUser();
        author.IsProfilePublic = true;
        await DbContext.SaveChangesAsync();
        return author;
    }

    private Model AddModel(User author, string name, PrivacySettings privacy = PrivacySettings.Public, bool isPublic = true)
    {
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = "Calibration print",
            License = LicenseTypes.MIT,
            Privacy = privacy,
            IsPublic = isPublic,
            AuthorId = author.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        DbContext.Models.Add(model);
        return model;
    }

    private static Category Category(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Description = name,
        Icon = "i",
        Color = "c",
        CreatedAt = DateTime.UtcNow
    };

    private async Task<SearchResponse> SearchAsync(string url)
    {
        using var client = Factory.CreateClient();
        var response = await client.GetAsync(url);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<SearchResponse>(new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        }))!;
    }

    private async Task SetPrivateSiteAsync()
    {
        if (!await DbContext.SystemSetups.AnyAsync())
        {
            DbContext.SystemSetups.Add(new SystemSetup
            {
                Id = Guid.NewGuid(),
                AllowPublicBrowsing = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            var setup = await DbContext.SystemSetups.FirstAsync();
            setup.AllowPublicBrowsing = false;
        }

        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISitePrivacyState>().Invalidate();
    }

    private static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("message").GetString()!;
    }

    [Fact(DisplayName = "When a public federated copy matches, model search returns peer provenance.")]
    public async Task SearchModels_FederatedImport_IncludesProvenance()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var peerId = Guid.NewGuid();
        const string remoteModelId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
        DbContext.FederatedInstances.Add(new FederatedInstance
        {
            Id = peerId,
            Name = "Qxpeer site",
            BaseUrl = "https://peer.qx.example",
            Status = FederationStatus.Active,
            IsEnabled = true,
            CreatedById = author.Id,
            CreatedAt = DateTime.UtcNow
        });
        var model = AddModel(author, "Qxfed visible");
        model.IsFederated = true;
        model.RemoteInstanceId = peerId.ToString();
        model.RemoteModelId = remoteModelId;
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxfed");

        // Assert
        var hit = result.Results.ShouldHaveSingleItem();
        hit.IsFederated.ShouldBeTrue();
        hit.RemoteInstanceName.ShouldBe("Qxpeer site");
        hit.RemoteSourceUrl.ShouldBe($"https://peer.qx.example/models/{remoteModelId}");
    }

    [Fact(DisplayName = "When only a staged remote catalog row exists, model search does not return it.")]
    public async Task SearchModels_StagedCatalogOnly_IsAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var peerId = Guid.NewGuid();
        DbContext.FederatedInstances.Add(new FederatedInstance
        {
            Id = peerId,
            Name = "Qxpeer site",
            BaseUrl = "https://peer.qx.example",
            Status = FederationStatus.Active,
            IsEnabled = true,
            CreatedById = author.Id,
            CreatedAt = DateTime.UtcNow
        });
        DbContext.FederatedModels.Add(new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = peerId,
            RemoteModelId = Guid.NewGuid(),
            RemoteModelName = "Qxstaged only hull",
            RemoteModelDescription = "staged",
            Direction = FederationDirection.Incoming,
            CreatedById = author.Id,
            CreatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxstaged");

        // Assert
        result.Results.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When a federated copy is hidden from the public catalog, model search omits it.")]
    public async Task SearchModels_HiddenFederatedCopy_IsAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var peerId = Guid.NewGuid();
        DbContext.FederatedInstances.Add(new FederatedInstance
        {
            Id = peerId,
            Name = "Qxpeer site",
            BaseUrl = "https://peer.qx.example",
            Status = FederationStatus.Active,
            IsEnabled = true,
            CreatedById = author.Id,
            CreatedAt = DateTime.UtcNow
        });
        var model = AddModel(author, "Qxfed hidden");
        model.IsFederated = true;
        model.IsPublic = false;
        model.RemoteInstanceId = peerId.ToString();
        model.RemoteModelId = Guid.NewGuid().ToString();
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search/models?query=qxfed");

        // Assert
        result.Results.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When federated provenance is returned, the JSON does not include federation tokens.")]
    public async Task SearchModels_FederatedImport_OmitsSecrets()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var peerId = Guid.NewGuid();
        DbContext.FederatedInstances.Add(new FederatedInstance
        {
            Id = peerId,
            Name = "Qxpeer site",
            BaseUrl = "https://peer.qx.example",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = "encrypted-peer-token",
            OurToken = "encrypted-our-token",
            CreatedById = author.Id,
            CreatedAt = DateTime.UtcNow
        });
        var model = AddModel(author, "Qxfed secret");
        model.IsFederated = true;
        model.RemoteInstanceId = peerId.ToString();
        model.RemoteModelId = Guid.NewGuid().ToString();
        await DbContext.SaveChangesAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search/models?query=qxfed");
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        json.ShouldContain("Qxpeer site");
        json.ShouldNotContain("encrypted-peer-token");
        json.ShouldNotContain("encrypted-our-token");
        json.ShouldNotContain("TheirToken");
        json.ShouldNotContain("OurToken");
    }
}
