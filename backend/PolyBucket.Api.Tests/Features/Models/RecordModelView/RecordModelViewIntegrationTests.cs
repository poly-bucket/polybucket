using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.RecordModelView;

[Collection("TestCollection")]
public class RecordModelViewIntegrationTests : BaseIntegrationTest
{
    public RecordModelViewIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When an anonymous caller views a public model, the view is counted.")]
    public async Task RecordView_AnonymousPublic_CountsView()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await PublicModel(owner.Id);
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/view", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("counted").GetBoolean().ShouldBeTrue();
        var stored = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        stored.Views.ShouldBe(1);
    }

    [Fact(DisplayName = "When the author views their model, the view is not counted.")]
    public async Task RecordView_Author_DoesNotCount()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await PublicModel(owner.Id);
        var client = await ClientFor(owner.Email);

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/view", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("counted").GetBoolean().ShouldBeFalse();
        var stored = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        stored.Views.ShouldBe(0);
    }

    [Fact(DisplayName = "When the same caller views a model twice, the second view is not counted.")]
    public async Task RecordView_SecondView_IsNotCounted()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await PublicModel(owner.Id);
        var client = Factory.CreateClient();
        await client.PostAsync($"/api/models/{model.Id}/view", null);

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/view", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("counted").GetBoolean().ShouldBeFalse();
        var stored = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        stored.Views.ShouldBe(1);
    }

    [Fact(DisplayName = "When a private model is viewed anonymously or by a stranger, the endpoint returns Forbidden.")]
    public async Task RecordView_PrivateModel_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await ModelFactory.CreateTestModel(owner.Id);
        model.Privacy = PrivacySettings.Private;
        model.IsPublic = false;
        await DbContext.SaveChangesAsync();
        var anonymous = Factory.CreateClient();
        var stranger = await ClientFor((await UserFactory.CreateTestUser()).Email);

        // Act
        var anonymousResponse = await anonymous.PostAsync($"/api/models/{model.Id}/view", null);
        var strangerResponse = await stranger.PostAsync($"/api/models/{model.Id}/view", null);

        // Assert
        anonymousResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        strangerResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When analytics are disabled, a view is not counted and the view total stays the same.")]
    public async Task RecordView_AnalyticsDisabled_DoesNotCount()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await PublicModel(owner.Id);
        var settings = await DbContext.ModelSettings.FirstAsync();
        settings.EnableModelAnalytics = false;
        await DbContext.SaveChangesAsync();
        ServiceScope.ServiceProvider.GetRequiredService<ISiteModelAdvancedPolicy>().Invalidate();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/view", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("counted").GetBoolean().ShouldBeFalse();
        var stored = await DbContext.Models.AsNoTracking().FirstAsync(m => m.Id == model.Id);
        stored.Views.ShouldBe(0);
    }

    [Fact(DisplayName = "When the site is private, an anonymous view returns 401 with the site access marker.")]
    public async Task RecordView_PrivateSiteAnonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var owner = await UserFactory.CreateTestUser();
        var model = await PublicModel(owner.Id);
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, false);
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsync($"/api/models/{model.Id}/view", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    private async Task<PolyBucket.Database.Entities.Models.Model> PublicModel(Guid authorId)
    {
        var model = await ModelFactory.CreateTestModel(authorId);
        model.Privacy = PrivacySettings.Public;
        model.IsPublic = true;
        model.Views = 0;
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
}
