using System.Net;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Tests.Factories;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetSupportedExtensionsByType;

[Collection("TestCollection")]
public class GetSupportedExtensionsByTypeIntegrationTests : BaseIntegrationTest
{
    public GetSupportedExtensionsByTypeIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the category case differs, the endpoint returns enabled extensions in priority order.")]
    public async Task GetSupportedExtensionsByType_MixedCase_ReturnsPriorityOrder()
    {
        // Arrange
        await ResetStateAsync();
        await FilesIntegrationSupport.AddFileTypeAsync(DbContext, ".rar", "Archive", 1, enabled: true);
        await FilesIntegrationSupport.AddFileTypeAsync(DbContext, ".7z", "Archive", 1, enabled: true);
        await FilesIntegrationSupport.AddFileTypeAsync(DbContext, ".zip", "Archive", 2, enabled: true);
        await FilesIntegrationSupport.AddFileTypeAsync(DbContext, ".tar", "Archive", 0, enabled: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/files/extensions/by-type/ArChIvE");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await FilesIntegrationSupport.ReadJsonAsync(response);
        var extensions = body.EnumerateArray().Select(item => item.GetString()!).ToList();
        extensions.ShouldBe([".7z", ".rar", ".zip"]);
        extensions.ShouldNotContain(".tar");
        var expected = await DbContext.FileTypeSettings.AsNoTracking()
            .Where(row => row.Enabled && row.Category.ToLower() == "archive")
            .OrderBy(row => row.Priority)
            .ThenBy(row => row.FileExtension)
            .Select(row => row.FileExtension)
            .ToListAsync();
        extensions.ShouldBe(expected);
    }

    [Fact(DisplayName = "When the category is unknown, the endpoint returns 200 and an empty list.")]
    public async Task GetSupportedExtensionsByType_UnknownCategory_ReturnsEmpty()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/files/extensions/by-type/does-not-exist");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await FilesIntegrationSupport.ReadJsonAsync(response);
        body.GetArrayLength().ShouldBe(0);
    }

    [Fact(DisplayName = "When the file type is whitespace, the endpoint returns 400.")]
    public async Task GetSupportedExtensionsByType_Whitespace_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync(new Uri("api/files/extensions/by-type/%20", UriKind.Relative));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("File type parameter is required");
    }
}
