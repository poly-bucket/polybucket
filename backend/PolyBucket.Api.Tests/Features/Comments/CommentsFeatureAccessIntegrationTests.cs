using System.Net;
using System.Net.Http.Json;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Comments;

[Collection("TestCollection")]
public class CommentsFeatureAccessIntegrationTests : CommentsIntegrationTest
{
    public CommentsFeatureAccessIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When comments are hidden, a signed-in user cannot read or write comments.")]
    public async Task CommentsHidden_ReadAndWrite_ReturnForbidden()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("comments-hidden@test.com", "User");
        await SetCommentsAccess(false, FeatureDisabledMode.Hidden);
        var targetId = Guid.NewGuid();

        // Act
        var read = await client.GetAsync($"/api/comments/target/model/{targetId}");
        var write = await client.PostAsJsonAsync("/api/comments", CommentBody(targetId, "hidden"));

        // Assert
        read.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadBody(read)).GetProperty("title").GetString().ShouldBe("Comments unavailable");
        write.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadBody(write)).GetProperty("title").GetString().ShouldBe("Comments disabled");
    }

    [Fact(DisplayName = "When comments are read-only, a user can read and cannot write.")]
    public async Task CommentsReadOnly_UserReadSucceedsAndUserWriteIsForbidden()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("comments-readonly-owner@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Read only target", "desc", author.Id);
        using var client = await ClientFor("comments-readonly@test.com", "User");
        await SetCommentsAccess(false, FeatureDisabledMode.ReadOnly);

        // Act
        var read = await client.GetAsync($"/api/comments/target/model/{model.Id}");
        var write = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "readonly"));

        // Assert
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        write.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadBody(write)).GetProperty("title").GetString().ShouldBe("Comments disabled");
    }

    [Fact(DisplayName = "When comments are read-only, a moderator can still write.")]
    public async Task CommentsReadOnly_ModeratorWrite_ReturnsOk()
    {
        // Arrange
        await ResetStateAsync();
        var author = await CreateTestUser("comments-readonly-author@test.com", Password);
        var model = await ModelFactory.CreateTestModel("Read only model", "desc", author.Id);
        using var client = await ClientFor("comments-readonly-mod@test.com", "Moderator");
        await SetCommentsAccess(false, FeatureDisabledMode.ReadOnly);

        // Act
        var response = await client.PostAsJsonAsync("/api/comments", CommentBody(model.Id, "Moderator note"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "When the comment id is not a guid, GET /api/comments/{id} returns BadRequest.")]
    public async Task GetComment_MalformedId_ReturnsBadRequest()
    {
        // Arrange
        await ResetStateAsync();
        using var client = await ClientFor("comments-bad-id@test.com", "User");

        // Act
        var response = await client.GetAsync("/api/comments/not-a-guid");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
