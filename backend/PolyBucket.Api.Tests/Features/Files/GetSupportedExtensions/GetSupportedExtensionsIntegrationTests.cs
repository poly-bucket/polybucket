using System.Net;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Factories;
using PolyBucket.Api.Tests.Features.Authentication;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetSupportedExtensions;

[Collection("TestCollection")]
public class GetSupportedExtensionsIntegrationTests : BaseIntegrationTest
{
    public GetSupportedExtensionsIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When extensions are requested, the endpoint returns enabled extensions in order and omits disabled ones.")]
    public async Task GetSupportedExtensions_ReturnsEnabledExtensionsInOrder()
    {
        // Arrange
        await ResetStateAsync();
        await FilesIntegrationSupport.AddFileTypeAsync(DbContext, ".zzz-disabled", "Archive", 1, enabled: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/files/extensions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await FilesIntegrationSupport.ReadJsonAsync(response);
        var extensions = body.EnumerateArray().Select(item => item.GetString()!).ToList();
        var expected = await DbContext.FileTypeSettings.AsNoTracking()
            .Where(row => row.Enabled)
            .OrderBy(row => row.FileExtension)
            .Select(row => row.FileExtension)
            .ToListAsync();
        extensions.ShouldBe(expected);
        extensions.ShouldNotContain(".zzz-disabled");
    }

    [Fact(DisplayName = "When every file type is disabled, the extensions endpoint returns an empty list.")]
    public async Task GetSupportedExtensions_WhenAllTypesDisabled_ReturnsEmpty()
    {
        // Arrange
        await ResetStateAsync();
        var rows = await DbContext.FileTypeSettings.ToListAsync();
        foreach (var row in rows)
        {
            row.Enabled = false;
        }

        await DbContext.SaveChangesAsync();
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/files/extensions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await FilesIntegrationSupport.ReadJsonAsync(response);
        body.GetArrayLength().ShouldBe(0);
    }

    [Fact(DisplayName = "When the site is private, anonymous extensions request returns 401.")]
    public async Task GetSupportedExtensions_PrivateSite_AnonymousReturns401()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, allowed: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/files/extensions");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }
}
