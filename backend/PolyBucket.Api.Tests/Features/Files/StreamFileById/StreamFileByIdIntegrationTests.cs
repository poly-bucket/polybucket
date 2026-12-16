using System.Net;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Middleware;
using PolyBucket.Api.Tests.Factories;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Storage;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.StreamFileById;

[Collection("TestCollection")]
public class StreamFileByIdIntegrationTests : BaseIntegrationTest
{
    public StreamFileByIdIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When model downloads are disabled, stream by file id returns 403.")]
    public async Task StreamFile_WhenDownloadsDisabled_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Downloads disabled");
    }

    [Fact(DisplayName = "When anonymous downloads are disabled, stream by file id returns 401.")]
    public async Task StreamFile_WhenAnonymousDownloadsDisabled_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: false, enableDownloads: true);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Sign in required");
    }

    [Fact(DisplayName = "When the signed-in user lacks model.download, stream by file id returns 403.")]
    public async Task StreamFile_WhenUserLacksDownloadPermission_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: false, enableDownloads: true);
        await AuthHostSupport.RemovePermissionAsync(DbContext, "User", PermissionConstants.MODEL_DOWNLOAD);
        try
        {
            var user = await CreateTestUser();
            var token = await GetAuthToken(user.Email, "TestPassword123!");
            using var client = Factory.CreateClient();
            FilesIntegrationSupport.SetBearer(client, token);

            // Act
            var response = await client.GetAsync($"/api/files/stream/{Guid.NewGuid()}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        finally
        {
            await FilesIntegrationSupport.RestoreModelDownloadPermissionAsync(DbContext);
        }
    }

    [Fact(DisplayName = "When the file id is not a GUID, stream by file id returns 400.")]
    public async Task StreamFile_WhenIdIsNotAGuid_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/files/stream/not-a-guid");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the file id is unknown, stream by file id returns 404.")]
    public async Task StreamFile_WhenFileIsUnknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).ShouldContain("File not found");
    }

    [Theory(DisplayName = "When anonymous downloads are allowed, public and unlisted files stream the stored bytes.")]
    [InlineData(PrivacySettings.Public)]
    [InlineData(PrivacySettings.Unlisted)]
    public async Task StreamFile_AnonymousAllowed_PublicOrUnlisted_ReturnsBytes(PrivacySettings privacy)
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        var author = await CreateTestUser();
        var model = await ModelFactory.CreateTestModel(author.Id);
        model.Privacy = privacy;
        await DbContext.SaveChangesAsync();
        using var scope = Factory.Services.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();
        var payload = new byte[] { 9, 8, 7, 6 };
        var objectKey = await FilesIntegrationSupport.UploadAsync(storage, payload);
        try
        {
            var file = await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "widget.stl", objectKey);
            using var client = Factory.CreateClient();

            // Act
            var response = await client.GetAsync($"/api/files/stream/{file.Id}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsByteArrayAsync()).ShouldBe(payload);
            FilesIntegrationSupport.Header(response, "Content-Disposition").ShouldBe("attachment; filename=\"widget.stl\"");
            FilesIntegrationSupport.Header(response, "Cache-Control").ShouldBe("public, max-age=3600");
        }
        finally
        {
            await storage.DeleteAsync(objectKey);
        }
    }

    [Fact(DisplayName = "When the stored object is missing, stream by file id returns 500.")]
    public async Task StreamFile_WhenObjectIsMissing_Returns500()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        var author = await CreateTestUser();
        var model = await ModelFactory.CreateTestModel(author.Id);
        var file = await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "missing.stl", $"tests/missing-{Guid.NewGuid():N}.bin");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/{file.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await response.Content.ReadAsStringAsync()).ShouldContain("An error occurred while streaming the file");
    }

    [Fact(DisplayName = "When anonymous downloads are allowed, a private file returns 403.")]
    public async Task StreamFile_Anonymous_PrivateModel_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        var author = await CreateTestUser();
        var model = await ModelFactory.CreateTestModel(author.Id);
        model.Privacy = PrivacySettings.Private;
        await DbContext.SaveChangesAsync();
        var file = await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "secret.stl", "objects/secret.stl");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/{file.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the caller is the author, a private file streams the stored bytes.")]
    public async Task StreamFile_Author_PrivateModel_ReturnsBytes()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: false, enableDownloads: true);
        var author = await CreateTestUser();
        var token = await GetAuthToken(author.Email, "TestPassword123!");
        var model = await ModelFactory.CreateTestModel(author.Id);
        model.Privacy = PrivacySettings.Private;
        await DbContext.SaveChangesAsync();
        using var scope = Factory.Services.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();
        var payload = new byte[] { 4, 5, 6 };
        var objectKey = await FilesIntegrationSupport.UploadAsync(storage, payload);
        try
        {
            var file = await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "secret.stl", objectKey);
            using var client = Factory.CreateClient();
            FilesIntegrationSupport.SetBearer(client, token);

            // Act
            var response = await client.GetAsync($"/api/files/stream/{file.Id}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsByteArrayAsync()).ShouldBe(payload);
        }
        finally
        {
            await storage.DeleteAsync(objectKey);
        }
    }

    [Fact(DisplayName = "When the site is private, anonymous stream by file id returns 401 and the site access marker.")]
    public async Task StreamFile_PrivateSite_AnonymousReturns401()
    {
        // Arrange
        await ResetStateAsync();
        await AuthHostSupport.SetPublicBrowsingAsync(DbContext, ServiceScope.ServiceProvider, allowed: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Headers.GetValues(PrivateSiteAccessMiddleware.MarkerHeader).Single()
            .ShouldBe(PrivateSiteAccessMiddleware.MarkerValue);
    }

    private Task SetPolicyAsync(bool allowAnonDownloads, bool enableDownloads) =>
        FilesIntegrationSupport.SetDownloadPolicyAsync(DbContext, ServiceScope.ServiceProvider, allowAnonDownloads, enableDownloads);
}
