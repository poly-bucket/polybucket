using System.Net;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.GetUserPrinters;

[Collection("TestCollection")]
public class GetUserPrintersIntegrationTests : BaseIntegrationTest
{
    public GetUserPrintersIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When a user has no stored printers, the printers list is empty.")]
    public async Task GetUserPrinters_Valid_ReturnsEmptyList()
    {
        // Arrange
        await ResetStateAsync();
        var user = await CreateTestUser("printers-empty@test.com");
        var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/users/{user.Id}/printers");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("printers").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("totalPrinterCount").GetInt32().ShouldBe(0);
    }
}
