using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Storage;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelThumbnail;

[Collection("TestCollection")]
public class GetModelThumbnailIntegrationTests : BaseIntegrationTest
{
    public GetModelThumbnailIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a public cover exists, the thumbnail endpoint returns the image and a public cache header.")]
    public async Task GetThumbnail_PublicCover_ReturnsPublicCache()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Public;
        await StoreCover(model);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}/thumbnail/cover.png");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().ShouldBe("public, max-age=86400, immutable");
    }

    [Fact(DisplayName = "When a stranger requests a private cover, the thumbnail endpoint returns Forbidden.")]
    public async Task GetThumbnail_PrivateStranger_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.ThumbnailUrl = $"models/{model.Id}/cover.png";
        await DbContext.SaveChangesAsync();
        var stranger = await UserFactory.CreateTestUser();
        var client = await ClientFor(stranger.Email);

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}/thumbnail/cover.png");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the owner requests a private cover, the thumbnail endpoint returns a private cache header.")]
    public async Task GetThumbnail_PrivateOwner_ReturnsPrivateCache()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Private;
        await StoreCover(model);
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}/thumbnail/cover.png");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cache = response.Headers.CacheControl!;
        cache.Private.ShouldBeTrue();
        cache.MaxAge.ShouldBe(TimeSpan.FromSeconds(3600));
    }

    [Fact(DisplayName = "When the file name is not the cover, the thumbnail endpoint returns NotFound.")]
    public async Task GetThumbnail_WrongFileName_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Public;
        model.ThumbnailUrl = $"models/{model.Id}/cover.png";
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}/thumbnail/part.stl");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the site is private, an anonymous thumbnail request returns 401 with the site access marker.")]
    public async Task GetThumbnail_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}/thumbnail/cover.png");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    private async Task StoreCover(PolyBucket.Database.Entities.Models.Model model)
    {
        var key = $"models/{model.Id}/cover.png";
        using var scope = Factory.Services.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();
        await using var stream = new MemoryStream([1, 2, 3, 4]);
        await storage.UploadAsync(key, stream, "image/png");
        model.ThumbnailUrl = key;
        await DbContext.SaveChangesAsync();
    }

    private async Task<HttpClient> ClientFor(string email)
    {
        var client = Factory.CreateClient();
        var token = await GetAuthTokenWithClient(client, email, "TestPassword123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
