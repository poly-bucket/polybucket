using System.Net;
using System.Net.Http.Json;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.ModerateAllUserComments;

[Collection("TestCollection")]
public class ModerateAllUserCommentsIntegrationTests : CommentsIntegrationTest
{
    public ModerateAllUserCommentsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, ModerateAllUserComments returns Unauthorized.")]
    public async Task ModerateAllUserComments_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/user/{Guid.NewGuid()}/moderate-all", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user hides every comment by a user, the response is Forbidden.")]
    public async Task ModerateAllUserComments_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("moderate-all-user-owner@test.com");
        using var client = await ClientFor("moderate-all-user@test.com", "User");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/user/{seeded.Author.Id}/moderate-all", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a moderator hides a user's comments, another user's comments stay visible.")]
    public async Task ModerateAllUserComments_Moderator_HidesOnlyThatUser()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("moderate-all-owner@test.com", "visible");
        var already = await AddCommentAsync(seeded.Author, seeded.Model.Id, "already", moderated: true);
        var other = await CreateTestUser("moderate-all-other@test.com", Password);
        var otherModel = await ModelFactory.CreateTestModel("Other model", "desc", other.Id);
        var kept = await AddCommentAsync(other, otherModel.Id, "kept");
        using var client = await ClientFor("moderate-all-mod@test.com", "Moderator");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/user/{seeded.Author.Id}/moderate-all", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await FindCommentAsync(seeded.Comment.Id))!.IsHidden.ShouldBeTrue();
        (await FindCommentAsync(already.Id))!.IsHidden.ShouldBeTrue();
        (await FindCommentAsync(kept.Id))!.IsHidden.ShouldBeFalse();
    }

    [Fact(DisplayName = "When a moderator hides every comment by a user, new rows record reason and moderator while prior moderation stays unchanged.")]
    public async Task ModerateAllUserComments_Moderator_SetsReasonAndPreservesPriorModeration()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("moderate-all-detail-owner@test.com", "visible");
        var already = await AddCommentAsync(seeded.Author, seeded.Model.Id, "already", moderated: true);
        const string moderatorEmail = "moderate-all-detail-mod@test.com";
        using var client = await ClientFor(moderatorEmail, "Moderator");
        var moderator = await GetUserByEmailAsync(moderatorEmail);

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/user/{seeded.Author.Id}/moderate-all", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var fresh = await FindCommentAsync(seeded.Comment.Id);
        fresh!.ModerationReason.ShouldBe("spam");
        fresh.ModeratedByUserId.ShouldBe(moderator.Id);
        fresh.ModeratedAt.ShouldNotBeNull();
        var prior = await FindCommentAsync(already.Id);
        prior!.ModerationReason.ShouldBe("seed");
    }

    [Fact(DisplayName = "When the user does not exist, ModerateAllUserComments returns Ok.")]
    public async Task ModerateAllUserComments_UnknownUser_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("moderate-all-missing@test.com", "Moderator");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/user/{Guid.NewGuid()}/moderate-all", new { reason = "spam" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the reason is empty, ModerateAllUserComments returns BadRequest.")]
    public async Task ModerateAllUserComments_EmptyReason_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("moderate-all-empty-owner@test.com");
        using var client = await ClientFor("moderate-all-empty@test.com", "Moderator");

        // Act
        var response = await client.PostAsJsonAsync($"/api/comments/user/{seeded.Author.Id}/moderate-all", new { reason = "" });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
