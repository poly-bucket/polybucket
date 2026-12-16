using System.Net;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserComments;

[Collection("TestCollection")]
public class GetUserCommentsIntegrationTests : BaseIntegrationTest
{
    public GetUserCommentsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a user has no stored comments, the comments list is empty.")]
    public async Task GetUserComments_Valid_ReturnsEmptyList()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("comments-empty@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{user.Id}/comments");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("comments").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("totalCount").GetInt32().ShouldBe(0);
    }
}
