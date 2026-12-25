using System.Net;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments.DeleteAllCommentsForTarget;

[Collection("TestCollection")]
public class DeleteAllCommentsForTargetIntegrationTests : CommentsIntegrationTest
{
    public DeleteAllCommentsForTargetIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the request is unauthenticated, DeleteAllCommentsForTarget returns Unauthorized.")]
    public async Task DeleteAllCommentsForTarget_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();

        // Act
        var response = await client.DeleteAsync($"/api/comments/target/model/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When a user deletes every comment on a target, the response is Forbidden.")]
    public async Task DeleteAll_User_ReturnsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("delete-all-user-owner@test.com");
        using var client = await ClientFor("delete-all-user@test.com", "User");

        // Act
        var response = await client.DeleteAsync($"/api/comments/target/model/{seeded.Model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When a moderator deletes every comment on a target, the comments are deleted.")]
    public async Task DeleteAll_Moderator_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("delete-all-mod-owner@test.com");
        using var client = await ClientFor("delete-all-mod@test.com", "Moderator");

        // Act
        var response = await client.DeleteAsync($"/api/comments/target/model/{seeded.Model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await FindCommentAsync(seeded.Comment.Id)).ShouldBeNull();
    }

    [Fact(DisplayName = "When the target type is unknown, DeleteAllCommentsForTarget returns BadRequest.")]
    public async Task DeleteAll_UnknownType_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("delete-all-admin-type@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/comments/target/printer/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadBody(response)).GetProperty("message").GetString().ShouldBe("Invalid target type: printer");
    }

    [Fact(DisplayName = "When an admin deletes comments for a target, comments on another target remain.")]
    public async Task DeleteAll_Admin_DeletesOnlyThatTarget()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("delete-all-owner@test.com");
        var otherModel = await ModelFactory.CreateTestModel("Other target", "desc", seeded.Author.Id);
        var other = await AddCommentAsync(seeded.Author, otherModel.Id, "keep");
        using var client = await ClientFor("delete-all-admin@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/comments/target/model/{seeded.Model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await FindCommentAsync(seeded.Comment.Id)).ShouldBeNull();
        (await FindCommentAsync(other.Id)).ShouldNotBeNull();
    }

    [Fact(DisplayName = "When an admin deletes comments for a target, replies and reactions are removed.")]
    public async Task DeleteAll_Admin_RemovesRepliesAndReactions()
    {
        // Arrange
        await ResetStateAsync();
        var seeded = await SeedCommentAsync("delete-all-cascade@test.com");
        var reply = await AddCommentAsync(seeded.Author, seeded.Model.Id, "reply", seeded.Comment.Id);
        var reactor = await CreateTestUser("delete-all-reactor@test.com", Password);
        await AddCommentReactionAsync(seeded.Comment.Id, reactor.Id, CommentReactionType.Like);
        using var client = await ClientFor("delete-all-cascade-admin@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/comments/target/model/{seeded.Model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await FindCommentAsync(seeded.Comment.Id)).ShouldBeNull();
        (await FindCommentAsync(reply.Id)).ShouldBeNull();
        (await CountCommentReactionsAsync(seeded.Comment.Id)).ShouldBe(0);
    }

    [Fact(DisplayName = "When an admin deletes comments for a target that has none, the response is Ok.")]
    public async Task DeleteAll_EmptyTarget_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("delete-all-empty-owner@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Empty target", "desc", author.Id);
        using var client = await ClientFor("delete-all-empty-admin@test.com", "Admin");

        // Act
        var response = await client.DeleteAsync($"/api/comments/target/model/{model.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
