using System.Net;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetModelModerationStatus;

[Collection("TestCollection")]
public class GetModelModerationStatusIntegrationTests : ModelModerationIntegrationTest
{
    public GetModelModerationStatusIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, moderation status returns Unauthorized.")]
    public async Task GetModelModerationStatus_Anonymous_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/models/{Guid.NewGuid()}/moderation-status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the model is missing, moderation status returns NotFound.")]
    public async Task GetModelModerationStatus_Missing_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("status-missing@test.com", Password);
        using var client = await AuthorizedClient(user.Email);

        // Act
        var response = await client.GetAsync($"/api/models/{Guid.NewGuid()}/moderation-status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the model is deleted, moderation status returns NotFound.")]
    public async Task GetModelModerationStatus_Deleted_ReturnsNotFound()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        using var client = await AuthorizedClient(library.Author.Email);

        // Act
        var response = await client.GetAsync($"/api/models/{library.DeletedPending.Id}/moderation-status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When another user asks for the status, the response is Forbidden.")]
    public async Task GetModelModerationStatus_OtherUser_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        var other = await CreateTestUser("status-other@test.com", Password);
        using var client = await AuthorizedClient(other.Email);

        // Act
        var response = await client.GetAsync($"/api/models/{library.PendingPublic.Id}/moderation-status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the author asks about a pending model, the reviewer name is empty.")]
    public async Task GetModelModerationStatus_AuthorPending_ReturnsStatus()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        using var client = await AuthorizedClient(library.Author.Email);

        // Act
        var response = await client.GetAsync($"/api/models/{library.PendingPublic.Id}/moderation-status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("status").GetString().ShouldBe("Pending");
        ReviewerName(document.RootElement).ShouldBeNullOrEmpty();
    }

    [Fact(DisplayName = "When a moderator asks about an approved model, the reviewer name is returned.")]
    public async Task GetModelModerationStatus_Moderator_ReturnsReviewer()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserInRoleAsync("status-moderator@test.com", "Moderator");
        using var client = await AuthorizedClient("status-moderator@test.com");

        // Act
        var response = await client.GetAsync($"/api/models/{library.ApprovedByReviewer.Id}/moderation-status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("status").GetString().ShouldBe("Approved");
        ReviewerName(document.RootElement).ShouldBe(library.Reviewer.Username);
    }

    [Fact(DisplayName = "When an admin asks about an approved model, the reviewer name is returned.")]
    public async Task GetModelModerationStatus_Admin_ReturnsReviewer()
    {
        // Arrange
        await ResetStateAsync();
        var library = await SeedLibraryAsync();
        await CreateUserInRoleAsync("status-admin@test.com", "Admin");
        using var client = await AuthorizedClient("status-admin@test.com");

        // Act
        var response = await client.GetAsync($"/api/models/{library.ApprovedByReviewer.Id}/moderation-status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        ReviewerName(document.RootElement).ShouldBe(library.Reviewer.Username);
    }

    [Fact(DisplayName = "When the model has no moderation record, the author receives a null status.")]
    public async Task GetModelModerationStatus_NoRecord_ReturnsNullStatus()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("status-norecord@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Unreviewed", "No record yet", author.Id);
        using var client = await AuthorizedClient(author.Email);

        // Act
        var response = await client.GetAsync($"/api/models/{model.Id}/moderation-status");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("status").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    private static string? ReviewerName(JsonElement json)
    {
        if (!json.TryGetProperty("reviewedByUsername", out var reviewer) || reviewer.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return reviewer.GetString();
    }
}
