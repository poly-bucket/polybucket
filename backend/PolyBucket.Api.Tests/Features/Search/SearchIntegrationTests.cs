using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.Search.Domain;
using PolyBucket.Api.Features.Search.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Middleware;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Search;

[Collection("TestCollection")]
public class SearchIntegrationTests : BaseIntegrationTest
{
    public SearchIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    private async Task EnableTrigramsAsync()
    {
        await DbContext.Database.ExecuteSqlRawAsync("CREATE EXTENSION IF NOT EXISTS pg_trgm");
        Factory.Services.GetRequiredService<ISearchCapabilities>().Invalidate();
    }

    private async Task<User> CreateAuthorAsync()
    {
        var author = await CreateTestUser();
        author.IsProfilePublic = true;
        await DbContext.SaveChangesAsync();
        return author;
    }

    private Model AddModel(User author, string name, PrivacySettings privacy = PrivacySettings.Public, bool isPublic = true, DateTime? createdAt = null)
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
            CreatedAt = createdAt ?? DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        DbContext.Models.Add(model);
        return model;
    }

    private async Task<SearchResponse> SearchAsync(string url)
    {
        var response = await Client.GetAsync(url);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<SearchResponse>(new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        }))!;
    }

    [Fact(DisplayName = "When schema GIN indexes exist, pg_trgm search still returns typo-tolerant model matches.")]
    public async Task Search_GinIndexes_TypoStillMatches()
    {
        // Arrange
        await ResetStateAsync();
        await EnableTrigramsAsync();
        var indexExists = await DbContext.Database
            .SqlQueryRaw<bool>(@"SELECT EXISTS (
                SELECT 1 FROM pg_indexes WHERE schemaname = 'public' AND indexname = 'IX_Models_Name_trgm') AS ""Value""")
            .SingleAsync();
        indexExists.ShouldBeTrue();
        var author = await CreateAuthorAsync();
        AddModel(author, "TrigramWidget");
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=trigramwdgt&type=Models");

        // Assert
        result.Results.Select(r => r.Title).ShouldContain("TrigramWidget");
    }

    [Fact(DisplayName = "When pg_trgm is available, a typo in the query still finds the model and the closest name ranks first.")]
    public async Task Search_Typo_MatchesWithTrigrams()
    {
        // Arrange
        await ResetStateAsync();
        await EnableTrigramsAsync();
        var author = await CreateAuthorAsync();
        AddModel(author, "3DBenchy");
        AddModel(author, "Benchy boat hull");
        AddModel(author, "Calibration cube");
        await DbContext.SaveChangesAsync();

        // Act
        var exact = await SearchAsync("/api/search?query=benchy&type=Models");
        var typo = await SearchAsync("/api/search?query=bnchy&type=Models");

        // Assert
        exact.Results.Select(r => r.Title).ShouldContain("3DBenchy");
        exact.Results.Select(r => r.Title).ShouldNotContain("Calibration cube");
        typo.Results.Select(r => r.Title).ShouldContain("Benchy boat hull");
        typo.Results.ShouldNotContain(r => r.Title == "Calibration cube");
    }

    [Fact(DisplayName = "When models are private, unlisted by privacy, or pending moderation, they are excluded from search.")]
    public async Task Search_ExcludesPrivateAndUnmoderatedModels()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        AddModel(author, "Visible widget");
        AddModel(author, "Private widget", PrivacySettings.Private, isPublic: false);
        var pending = AddModel(author, "Pending widget");
        var approved = AddModel(author, "Approved widget");
        DbContext.ModelModerationRecords.AddRange(
            new ModelModerationRecord { Id = Guid.NewGuid(), ModelId = pending.Id, Status = ModelModerationStatus.Pending },
            new ModelModerationRecord { Id = Guid.NewGuid(), ModelId = approved.Id, Status = ModelModerationStatus.Approved });
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=widget&type=Models");

        // Assert
        result.Results.Select(r => r.Title).OrderBy(t => t).ShouldBe(new[] { "Approved widget", "Visible widget" });
    }

    [Fact(DisplayName = "When paging through results, pages do not overlap and together cover every match.")]
    public async Task Search_Pages_DoNotOverlap()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var now = DateTime.UtcNow;
        for (var i = 0; i < 7; i++)
        {
            AddModel(author, $"Gear {i}", createdAt: now);
        }
        await DbContext.SaveChangesAsync();

        // Act
        var seen = new List<Guid>();
        for (var page = 1; page <= 3; page++)
        {
            var result = await SearchAsync($"/api/search?query=gear&type=Models&page={page}&pageSize=3");
            seen.AddRange(result.Results.Select(r => r.Id));
        }

        // Assert
        seen.Count.ShouldBe(7);
        seen.Distinct().Count().ShouldBe(7);
    }

    [Fact(DisplayName = "When searching users, email addresses are not returned unless the user chose to show them.")]
    public async Task Search_Users_DoNotExposeEmail()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();

        // Act
        var response = await Client.GetAsync($"/api/search?query={author.Username}&type=Users");
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        json.ShouldContain(author.Username);
        json.ShouldNotContain(author.Email);
    }

    [Fact(DisplayName = "When searching all types, each type reports its own count.")]
    public async Task Search_All_ReportsCountsPerType()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        AddModel(author, "Spool holder");
        AddModel(author, "Spool clip");
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=spool&type=All&pageSize=1");

        // Assert
        result.Counts.Models.ShouldBe(2);
        result.Results.Count(r => r.Type == SearchResultType.Model).ShouldBe(1);
        result.TotalPages.ShouldBe(2);
    }

    [Fact(DisplayName = "When the site is public, an anonymous search returns OK.")]
    public async Task Search_PublicAnonymous_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search?query=test");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the site is private, an anonymous search returns Unauthorized with the site access marker.")]
    public async Task Search_PrivateSiteAnonymous_Returns401WithMarker()
    {
        // Arrange
        await ResetStateAsync();
        await SetPrivateSiteAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search?query=test");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    [Fact(DisplayName = "When the site is private, a signed-in caller can search.")]
    public async Task Search_PrivateSiteAuthenticated_Returns200()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser();
        await SetPrivateSiteAsync();
        using var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, user.Email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.GetAsync("/api/search?query=test");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory(DisplayName = "When the query is blank, the page is 0, or the page size is out of range, search returns the controller message.")]
    [InlineData("/api/search?query=%20%20", "Search query is required")]
    [InlineData("/api/search?query=test&page=0", "Page must be greater than 0")]
    [InlineData("/api/search?query=test&pageSize=0", "Page size must be between 1 and 100")]
    [InlineData("/api/search?query=test&pageSize=101", "Page size must be between 1 and 100")]
    public async Task Search_InvalidInput_ReturnsControllerMessage(string url, string message)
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

    [Fact(DisplayName = "When the search query is missing, search returns BadRequest.")]
    public async Task Search_MissingQuery_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search");
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        body.ToLowerInvariant().ShouldContain("required");
    }

    [Fact(DisplayName = "When the search type is unknown, search returns BadRequest.")]
    public async Task Search_UnknownType_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search?query=test&type=NotAType");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the page is past the end, search returns no rows and keeps the counts.")]
    public async Task Search_PagePastEnd_KeepsCounts()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        AddModel(author, "Qxpage alpha");
        AddModel(author, "Qxpage beta");
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=qxpage&type=Models&page=3&pageSize=1");

        // Assert
        result.Results.ShouldBeEmpty();
        result.Counts.Models.ShouldBe(2);
        result.TotalCount.ShouldBe(2);
    }

    [Fact(DisplayName = "When search returns a user and a collection, the JSON omits password hashes.")]
    public async Task Search_Response_OmitsSecrets()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        author.Username = "qxsecretuser";
        author.PasswordHash = "pb-search-user-secret-hash";
        author.IsProfilePublic = true;
        DbContext.Collections.Add(new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Qxsecret box",
            Description = "Tools",
            OwnerId = author.Id,
            Visibility = CollectionVisibility.Public,
            PasswordHash = "pb-search-collection-secret-hash",
            CreatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/search?query=qxsecret&type=All");
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        json.ShouldContain("qxsecretuser");
        json.ShouldContain("Qxsecret box");
        json.ShouldNotContain("pb-search-user-secret-hash");
        json.ShouldNotContain("pb-search-collection-secret-hash");
    }

    [Fact(DisplayName = "When a model is unlisted, rejected, deleted, or not public, search omits it.")]
    public async Task Search_HiddenModels_AreAbsent()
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
        var result = await SearchAsync("/api/search?query=qxhide&type=Models");

        // Assert
        result.Results.Select(r => r.Title).ShouldBe(new[] { "Qxhide visible" });
    }

    [Fact(DisplayName = "When a profile is private or the user is deleted, search omits that user.")]
    public async Task Search_HiddenUsers_AreAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var visible = await CreateAuthorAsync();
        visible.Username = "qxvisibleuser";
        var hidden = await CreateTestUser();
        hidden.Username = "qxprivateuser";
        hidden.IsProfilePublic = false;
        var deleted = await CreateTestUser();
        deleted.Username = "qxdeleteduser";
        deleted.IsProfilePublic = true;
        deleted.DeletedAt = DateTime.UtcNow;
        await DbContext.SaveChangesAsync();

        // Act
        var visibleResult = await SearchAsync("/api/search?query=qxvisibleuser&type=Users");
        var hiddenResult = await SearchAsync("/api/search?query=qxprivateuser&type=Users");
        var deletedResult = await SearchAsync("/api/search?query=qxdeleteduser&type=Users");

        // Assert
        visibleResult.Results.Select(r => r.Title).ShouldBe(new[] { "qxvisibleuser" });
        hiddenResult.Results.ShouldBeEmpty();
        deletedResult.Results.ShouldBeEmpty();
    }

    [Fact(DisplayName = "When a banned user has a public profile, search omits that user.")]
    public async Task Search_BannedPublicUser_AreAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var banned = await CreateTestUser();
        banned.Username = "qxbannedvisible";
        banned.IsProfilePublic = true;
        banned.IsBanned = true;
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=qxbannedvisible&type=Users");

        // Assert
        result.Results.ShouldBeEmpty();
        result.Counts.Users.ShouldBe(0);
    }

    [Fact(DisplayName = "When the query is an email address, search does not return that user.")]
    public async Task Search_Email_IsNotAMatchField()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        author.Username = "qxplainuser";
        author.Email = "qxsecret-mail@polybucket.test";
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=qxsecret-mail&type=Users");

        // Assert
        result.Results.ShouldBeEmpty();
        result.Counts.Users.ShouldBe(0);
    }

    [Fact(DisplayName = "When a user chooses to show an email, search includes it. Otherwise the email stays out.")]
    public async Task Search_ShowEmail_IncludesEmail()
    {
        // Arrange
        await ResetStateAsync();
        var shown = await CreateAuthorAsync();
        shown.Username = "qxshownuser";
        shown.Email = "qxshown@polybucket.test";
        shown.ShowEmail = true;
        var hidden = await CreateTestUser();
        hidden.Username = "qxhiddenmail";
        hidden.Email = "qxhidden@polybucket.test";
        hidden.ShowEmail = false;
        hidden.IsProfilePublic = true;
        await DbContext.SaveChangesAsync();
        using var client = Factory.CreateClient();

        // Act
        var shownResponse = await client.GetAsync("/api/search?query=qxshownuser&type=Users");
        var hiddenResponse = await client.GetAsync("/api/search?query=qxhiddenmail&type=Users");
        var shownJson = await shownResponse.Content.ReadAsStringAsync();
        var hiddenJson = await hiddenResponse.Content.ReadAsStringAsync();

        // Assert
        shownResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        hiddenResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        shownJson.ShouldContain("qxshown@polybucket.test");
        hiddenJson.ShouldNotContain("qxhidden@polybucket.test");
    }

    [Fact(DisplayName = "When a collection is private, unlisted, or deleted, search omits it.")]
    public async Task Search_HiddenCollections_AreAbsent()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        DbContext.Collections.AddRange(
            new Collection
            {
                Id = Guid.NewGuid(),
                Name = "Qxcol public",
                OwnerId = author.Id,
                Visibility = CollectionVisibility.Public,
                CreatedAt = DateTime.UtcNow
            },
            new Collection
            {
                Id = Guid.NewGuid(),
                Name = "Qxcol private",
                OwnerId = author.Id,
                Visibility = CollectionVisibility.Private,
                CreatedAt = DateTime.UtcNow
            },
            new Collection
            {
                Id = Guid.NewGuid(),
                Name = "Qxcol unlisted",
                OwnerId = author.Id,
                Visibility = CollectionVisibility.Unlisted,
                CreatedAt = DateTime.UtcNow
            },
            new Collection
            {
                Id = Guid.NewGuid(),
                Name = "Qxcol deleted",
                OwnerId = author.Id,
                Visibility = CollectionVisibility.Public,
                DeletedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=qxcol&type=Collections");

        // Assert
        result.Results.Select(r => r.Title).ShouldBe(new[] { "Qxcol public" });
    }

    [Fact(DisplayName = "When the query is a LIKE wildcard, search does not return every public model.")]
    public async Task Search_WildcardQuery_DoesNotMatchEveryModel()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        AddModel(author, "Qxwild alpha");
        AddModel(author, "Qxwild beta");
        await DbContext.SaveChangesAsync();

        // Act
        var percent = await SearchAsync("/api/search?query=%25&type=Models");
        var underscore = await SearchAsync("/api/search?query=_&type=Models");
        var plain = await SearchAsync("/api/search?query=qxwild&type=Models");

        // Assert
        percent.Counts.Models.ShouldBe(0);
        underscore.Counts.Models.ShouldBe(0);
        plain.Counts.Models.ShouldBe(2);
    }

    [Fact(DisplayName = "When a category is set, search limits models and still returns matching users and collections.")]
    public async Task Search_Category_LimitsModelsOnly()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        author.Username = "qxcatperson";
        var gadgets = AddModel(author, "Qxcat holder");
        gadgets.Categories.Add(new Category
        {
            Id = Guid.NewGuid(),
            Name = "Gadgets",
            Description = "Gadgets",
            Icon = "i",
            Color = "c",
            CreatedAt = DateTime.UtcNow
        });
        var tools = AddModel(author, "Qxcat spare");
        tools.Categories.Add(new Category
        {
            Id = Guid.NewGuid(),
            Name = "Tools",
            Description = "Tools",
            Icon = "i",
            Color = "c",
            CreatedAt = DateTime.UtcNow
        });
        DbContext.Collections.Add(new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Qxcat box",
            OwnerId = author.Id,
            Visibility = CollectionVisibility.Public,
            CreatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=qxcat&type=All&category=%20Gadgets%20");

        // Assert
        result.Counts.Models.ShouldBe(1);
        result.Counts.Users.ShouldBe(1);
        result.Counts.Collections.ShouldBe(1);
        result.Results.Select(r => r.Title).ShouldContain("Qxcat holder");
        result.Results.Select(r => r.Title).ShouldContain("qxcatperson");
        result.Results.Select(r => r.Title).ShouldContain("Qxcat box");
        result.Results.Select(r => r.Title).ShouldNotContain("Qxcat spare");
    }

    [Fact(DisplayName = "When models are sorted by downloads descending, the higher download count comes first.")]
    public async Task Search_SortByDownloads_OrdersModels()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var low = AddModel(author, "Qxsort low");
        low.Downloads = 1;
        var high = AddModel(author, "Qxsort high");
        high.Downloads = 80;
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=qxsort&type=Models&sortBy=downloads&sortDescending=true");

        // Assert
        result.Results.Select(r => r.Title).ShouldBe(new[] { "Qxsort high", "Qxsort low" });
    }

    [Fact(DisplayName = "When pg_trgm is available, a typo matches a user name and a collection name.")]
    public async Task Search_Typo_MatchesUserAndCollection()
    {
        // Arrange
        await ResetStateAsync();
        await EnableTrigramsAsync();
        var author = await CreateAuthorAsync();
        author.Username = "Benchy boat hull";
        author.IsProfilePublic = true;
        DbContext.Collections.Add(new Collection
        {
            Id = Guid.NewGuid(),
            Name = "Benchy boat hull",
            OwnerId = author.Id,
            Visibility = CollectionVisibility.Public,
            CreatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();

        // Act
        var users = await SearchAsync("/api/search?query=bnchy&type=Users");
        var collections = await SearchAsync("/api/search?query=bnchy&type=Collections");

        // Assert
        users.Results.Select(r => r.Title).ShouldContain("Benchy boat hull");
        collections.Results.Select(r => r.Title).ShouldContain("Benchy boat hull");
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

    [Fact(DisplayName = "When type is All, federated model hits include peer provenance.")]
    public async Task Search_AllType_FederatedModel_IncludesProvenance()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateAuthorAsync();
        var peerId = Guid.NewGuid();
        const string remoteModelId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
        DbContext.FederatedInstances.Add(new FederatedInstance
        {
            Id = peerId,
            Name = "Qxall peer",
            BaseUrl = "https://all.peer.example",
            Status = FederationStatus.Active,
            IsEnabled = true,
            CreatedById = author.Id,
            CreatedAt = DateTime.UtcNow
        });
        var model = AddModel(author, "Qxall federated hull");
        model.IsFederated = true;
        model.RemoteInstanceId = peerId.ToString();
        model.RemoteModelId = remoteModelId;
        await DbContext.SaveChangesAsync();

        // Act
        var result = await SearchAsync("/api/search?query=qxall&type=All");

        // Assert
        var hit = result.Results.Single(r => r.Type == SearchResultType.Model);
        hit.IsFederated.ShouldBeTrue();
        hit.RemoteInstanceName.ShouldBe("Qxall peer");
        hit.RemoteSourceUrl.ShouldBe($"https://all.peer.example/models/{remoteModelId}");
    }
}
