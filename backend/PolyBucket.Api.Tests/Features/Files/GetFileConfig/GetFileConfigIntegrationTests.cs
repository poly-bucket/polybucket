using System.Net;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Factories;
using PolyBucket.Api.Tests.Features.Authentication;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetFileConfig;

[Collection("TestCollection")]
public class GetFileConfigIntegrationTests : BaseIntegrationTest
{
    public GetFileConfigIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the site is public, anonymous file config returns enabled extensions and the site size limit.")]
    public async Task GetFileConfig_Anonymous_ReturnsEnabledExtensionsAndSiteLimit()
    {
        // Arrange
        await ResetStateAsync();
        const long maxFileSize = 42_424_242;
        await FilesIntegrationSupport.SetSiteUploadLimitsAsync(DbContext, maxFileSize, 4);
        await FilesIntegrationSupport.AddFileTypeAsync(DbContext, ".zzz-disabled", "Archive", 1, enabled: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/files/config");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await FilesIntegrationSupport.ReadJsonAsync(response);
        body.GetProperty("maxTotalFileSize").GetInt64().ShouldBe(maxFileSize);
        body.GetProperty("maxFilesPerUpload").GetInt32().ShouldBe(4);
        var extensions = body.GetProperty("supportedExtensions").EnumerateArray().Select(item => item.GetString()!).ToList();
        extensions.ShouldContain(".stl");
        extensions.ShouldNotContain(".zzz-disabled");
        var expected = await DbContext.FileTypeSettings.AsNoTracking()
            .Where(row => row.Enabled)
            .OrderBy(row => row.Category)
            .ThenBy(row => row.Priority)
            .Select(row => row.FileExtension)
            .ToListAsync();
        extensions.ShouldBe(expected);
    }

    [Fact(DisplayName = "When the site is private, anonymous file config returns 401 and a signed-in caller returns 200.")]
    public async Task GetFileConfig_PrivateSite_Anonymous401AndAuthenticated200()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, allowed: false);
        var user = await CreateTestUser();
        var token = await GetAuthToken(user.Email, "TestPassword123!");
        using var anonymous = Factory.CreateClient();
        using var authenticated = Factory.CreateClient();
        FilesIntegrationSupport.SetBearer(authenticated, token);

        // Act
        var anonymousResponse = await anonymous.GetAsync("/api/files/config");
        var authenticatedResponse = await authenticated.GetAsync("/api/files/config");

        // Assert
        anonymousResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        anonymousResponse.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
        authenticatedResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
