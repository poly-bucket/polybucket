using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Api.Features.ACL.Domain;
using PolyBucket.Api.Features.Files.StreamModelFile.Http;
using PolyBucket.Api.Tests.Factories;
using PolyBucket.Api.Tests.Features.Authentication;
using PolyBucket.Storage;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.StreamModelFile;

[Collection("TestCollection")]
public class StreamModelFileIntegrationTests : BaseIntegrationTest
{
    public StreamModelFileIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When model downloads are disabled, stream model file returns 403.")]
    public async Task StreamModelFile_WhenDownloadsDisabled_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: false);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/model/{Guid.NewGuid()}/part.stl");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Downloads disabled");
    }

    [Fact(DisplayName = "When anonymous downloads are disabled, stream model file returns 401.")]
    public async Task StreamModelFile_WhenAnonymousDownloadsDisabled_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: false, enableDownloads: true);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/model/{Guid.NewGuid()}/part.stl");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Sign in required");
    }

    [Fact(DisplayName = "When the signed-in user lacks model.download, stream model file returns 403.")]
    public async Task StreamModelFile_WhenUserLacksDownloadPermission_Returns403()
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
            var response = await client.GetAsync($"/api/files/stream/model/{Guid.NewGuid()}/part.stl");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        finally
        {
            await FilesIntegrationSupport.RestoreModelDownloadPermissionAsync(DbContext);
        }
    }

    [Fact(DisplayName = "When the model id is not a GUID, stream model file returns 400.")]
    public async Task StreamModelFile_WhenModelIdIsNotAGuid_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/files/stream/model/not-a-guid/part.stl");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the model is unknown, stream model file returns 404.")]
    public async Task StreamModelFile_WhenModelIsUnknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/model/{Guid.NewGuid()}/part.stl");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Model not found");
    }

    [Fact(DisplayName = "When the file name is not on the model, stream model file returns 404 and the available names.")]
    public async Task StreamModelFile_WhenFileNameIsUnknown_ReturnsAvailableNames()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        var author = await CreateTestUser();
        var model = await ModelFactory.CreateTestModel(author.Id);
        await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "known.stl", "objects/known.stl");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/model/{model.Id}/missing.stl");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("known.stl");
        body.ShouldContain("missing.stl");
    }

    [Theory(DisplayName = "When the request uses the leaf name or a different case, stream model file returns the stored bytes.")]
    [InlineData("part.stl")]
    [InlineData("PART.STL")]
    public async Task StreamModelFile_LeafOrDifferentCase_ReturnsBytes(string requestedName)
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        var author = await CreateTestUser();
        var model = await ModelFactory.CreateTestModel(author.Id);
        using var scope = Factory.Services.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();
        var payload = new byte[] { 1, 2, 3, 4 };
        var objectKey = await FilesIntegrationSupport.UploadAsync(storage, payload);
        try
        {
            await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "files/part.stl", objectKey);
            using var client = Factory.CreateClient();

            // Act
            var response = await client.GetAsync($"/api/files/stream/model/{model.Id}/{requestedName}");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsByteArrayAsync()).ShouldBe(payload);
            FilesIntegrationSupport.Header(response, "Content-Disposition").ShouldBe("attachment; filename=\"files/part.stl\"");
        }
        finally
        {
            await storage.DeleteAsync(objectKey);
        }
    }

    [Fact(DisplayName = "When recordDownload is true, the first call counts and a second call by the same user does not.")]
    public async Task StreamModelFile_RecordDownload_DeduplicatesForTheSameUser()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: false, enableDownloads: true);
        var author = await CreateTestUser();
        var viewer = await CreateTestUser();
        var token = await GetAuthToken(viewer.Email, "TestPassword123!");
        var model = await ModelFactory.CreateTestModel(author.Id);
        using var scope = Factory.Services.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();
        var objectKey = await FilesIntegrationSupport.UploadAsync(storage, [7, 7, 7]);
        try
        {
            await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "part.stl", objectKey);
            using var client = Factory.CreateClient();
            FilesIntegrationSupport.SetBearer(client, token);
            var url = $"/api/files/stream/model/{model.Id}/part.stl?recordDownload=true";

            // Act
            var first = await client.GetAsync(url);
            var second = await client.GetAsync(url);

            // Assert
            first.StatusCode.ShouldBe(HttpStatusCode.OK);
            second.StatusCode.ShouldBe(HttpStatusCode.OK);
            FilesIntegrationSupport.Header(first, StreamModelFileDownloadCountHeaders.Downloads).ShouldBe("1");
            FilesIntegrationSupport.Header(first, StreamModelFileDownloadCountHeaders.Counted).ShouldBe("true");
            FilesIntegrationSupport.Header(second, StreamModelFileDownloadCountHeaders.Downloads).ShouldBe("1");
            FilesIntegrationSupport.Header(second, StreamModelFileDownloadCountHeaders.Counted).ShouldBe("false");
            DbContext.ChangeTracker.Clear();
            (await DbContext.Models.AsNoTracking().Where(item => item.Id == model.Id).Select(item => item.Downloads).SingleAsync()).ShouldBe(1);
            (await DbContext.ModelDownloadDedups.CountAsync(row => row.ModelId == model.Id)).ShouldBe(1);
        }
        finally
        {
            await storage.DeleteAsync(objectKey);
        }
    }

    [Fact(DisplayName = "When recordDownload is false, stream model file does not increase the download count.")]
    public async Task StreamModelFile_RecordDownloadFalse_DoesNotIncrement()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        var author = await CreateTestUser();
        var model = await ModelFactory.CreateTestModel(author.Id);
        using var scope = Factory.Services.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();
        var objectKey = await FilesIntegrationSupport.UploadAsync(storage, [1]);
        try
        {
            await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "part.stl", objectKey);
            using var client = Factory.CreateClient();

            // Act
            var response = await client.GetAsync($"/api/files/stream/model/{model.Id}/part.stl?recordDownload=false");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            DbContext.ChangeTracker.Clear();
            (await DbContext.Models.AsNoTracking().Where(item => item.Id == model.Id).Select(item => item.Downloads).SingleAsync()).ShouldBe(0);
        }
        finally
        {
            await storage.DeleteAsync(objectKey);
        }
    }

    [Fact(DisplayName = "When the author records a download, the download count stays unchanged.")]
    public async Task StreamModelFile_AuthorRecordDownload_DoesNotIncrement()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: false, enableDownloads: true);
        var author = await CreateTestUser();
        var token = await GetAuthToken(author.Email, "TestPassword123!");
        var model = await ModelFactory.CreateTestModel(author.Id);
        using var scope = Factory.Services.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();
        var objectKey = await FilesIntegrationSupport.UploadAsync(storage, [2]);
        try
        {
            await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "part.stl", objectKey);
            using var client = Factory.CreateClient();
            FilesIntegrationSupport.SetBearer(client, token);

            // Act
            var response = await client.GetAsync($"/api/files/stream/model/{model.Id}/part.stl?recordDownload=true");

            // Assert
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            DbContext.ChangeTracker.Clear();
            (await DbContext.Models.AsNoTracking().Where(item => item.Id == model.Id).Select(item => item.Downloads).SingleAsync()).ShouldBe(0);
        }
        finally
        {
            await storage.DeleteAsync(objectKey);
        }
    }

    [Fact(DisplayName = "When recordDownload is not a boolean, stream model file returns 400.")]
    public async Task StreamModelFile_WhenRecordDownloadIsNotABool_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/model/{Guid.NewGuid()}/part.stl?recordDownload=not-a-bool");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the file path is an HTTP URL without the bucket, stream model file returns 500.")]
    public async Task StreamModelFile_WhenPathOmitsBucket_Returns500()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        var author = await CreateTestUser();
        var model = await ModelFactory.CreateTestModel(author.Id);
        await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "part.stl", "http://example.com/other/part.stl");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/model/{model.Id}/part.stl");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await response.Content.ReadAsStringAsync()).ShouldContain("Invalid file path format");
    }

    [Fact(DisplayName = "When the stored object is missing, stream model file returns 500.")]
    public async Task StreamModelFile_WhenObjectIsMissing_Returns500()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        var author = await CreateTestUser();
        var model = await ModelFactory.CreateTestModel(author.Id);
        await FilesIntegrationSupport.AddModelFileAsync(DbContext, model, "part.stl", $"tests/missing-{Guid.NewGuid():N}.bin");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/model/{model.Id}/part.stl");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await response.Content.ReadAsStringAsync()).ShouldContain("An error occurred while streaming the file");
    }

    [Fact(DisplayName = "When the file name belongs to another model, stream model file returns 404.")]
    public async Task StreamModelFile_WhenFileBelongsToAnotherModel_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await SetPolicyAsync(allowAnonDownloads: true, enableDownloads: true);
        var author = await CreateTestUser();
        var first = await ModelFactory.CreateTestModel("First", "First", author.Id);
        var second = await ModelFactory.CreateTestModel("Second", "Second", author.Id);
        await FilesIntegrationSupport.AddModelFileAsync(DbContext, first, "only-a.stl", "objects/only-a.stl");
        await FilesIntegrationSupport.AddModelFileAsync(DbContext, second, "only-b.stl", "objects/only-b.stl");
        using var client = Factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/files/stream/model/{first.Id}/only-b.stl");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).ShouldContain("not found. Available files: only-a.stl");
    }

    private Task SetPolicyAsync(bool allowAnonDownloads, bool enableDownloads) =>
        FilesIntegrationSupport.SetDownloadPolicyAsync(DbContext, ServiceScope.ServiceProvider, allowAnonDownloads, enableDownloads);
}
