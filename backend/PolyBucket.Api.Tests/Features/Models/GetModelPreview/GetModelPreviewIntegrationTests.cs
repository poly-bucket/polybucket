using System.Net;
using System.Text.Json;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelPreview;

[Collection("TestCollection")]
public class GetModelPreviewIntegrationTests : BaseIntegrationTest
{
    public GetModelPreviewIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When no preview row exists, get model preview returns Ok and Pending.")]
    public async Task GetPreview_MissingRow_ReturnsPending()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{Guid.NewGuid()}/previews/thumbnail");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("status").GetString().ShouldBe("Pending");
    }

    [Fact(DisplayName = "When a preview row is stored, get model preview returns that status.")]
    public async Task GetPreview_StoredRow_ReturnsStatus()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        DbContext.ModelPreviews.Add(new ModelPreview
        {
            Id = Guid.NewGuid(),
            ModelId = model.Id,
            Size = "medium",
            PreviewUrl = "https://cdn.example/medium.png",
            StorageKey = "models/medium.png",
            Status = PreviewStatus.Completed,
            Width = 320,
            Height = 240,
            FileSizeBytes = 128,
            CreatedAt = DateTime.UtcNow
        });
        await DbContext.SaveChangesAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}/previews/medium");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("status").GetString().ShouldBe("Completed");
        doc.RootElement.GetProperty("previewUrl").GetString().ShouldBe("https://cdn.example/medium.png");
    }

    [Fact(DisplayName = "When the site is private, an anonymous preview request returns 401 with the site access marker.")]
    public async Task GetPreview_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{Guid.NewGuid()}/previews/thumbnail");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }
}
