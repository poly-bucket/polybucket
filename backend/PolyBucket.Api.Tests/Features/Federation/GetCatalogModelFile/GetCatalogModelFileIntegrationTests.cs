using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Storage;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalogModelFile;

[Collection("TestCollection")]
public class GetCatalogModelFileIntegrationTests : FederationIntegrationTest
{
    public GetCatalogModelFileIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the peer token is invalid, GET catalog file returns Unauthorized.")]
    public async Task GetFile_BadToken_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        using var client = WithBearer(Factory.CreateClient(), "not-a-jwt");

        // Act
        var response = await client.GetAsync($"/api/federation/catalog/models/{Guid.NewGuid()}/files/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        instance.IsEnabled.ShouldBeTrue();
    }

    [Fact(DisplayName = "When the model is private, GET catalog file returns Not Found.")]
    public async Task GetFile_PrivateModel_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var (model, file) = await SeedFileAsync("Private", isPublic: false, isFederated: false);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync($"/api/federation/catalog/models/{model.Id}/files/{file.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the model is federated, GET catalog file returns Not Found.")]
    public async Task GetFile_FederatedModel_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var (model, file) = await SeedFileAsync("Federated", isPublic: true, isFederated: true);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync($"/api/federation/catalog/models/{model.Id}/files/{file.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the file id is unknown, GET catalog file returns Not Found.")]
    public async Task GetFile_UnknownFile_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var (model, _) = await SeedFileAsync("Public", isPublic: true, isFederated: false);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync($"/api/federation/catalog/models/{model.Id}/files/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the file belongs to a public local model, GET catalog file returns the bytes.")]
    public async Task GetFile_PublicLocal_ReturnsBytes()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var payload = Encoding.UTF8.GetBytes("solid gear");
        var (model, file) = await SeedFileAsync("Public", isPublic: true, isFederated: false, payload);
        using var client = WithBearer(Factory.CreateClient(), await CreatePeerTokenAsync(instance.Id));

        // Act
        var response = await client.GetAsync($"/api/federation/catalog/models/{model.Id}/files/{file.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsByteArrayAsync()).ShouldBe(payload);
    }

    [Fact(DisplayName = "When federation is off, GET catalog file returns Forbidden.")]
    public async Task GetFile_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/federation/catalog/models/{Guid.NewGuid()}/files/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance name is missing, GET catalog file returns Service Unavailable.")]
    public async Task GetFile_MissingName_Returns503()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(instanceName: "");

        // Act
        var response = await Factory.CreateClient().GetAsync($"/api/federation/catalog/models/{Guid.NewGuid()}/files/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    private async Task<(Model Model, ModelFile File)> SeedFileAsync(string name, bool isPublic, bool isFederated, byte[]? payload = null)
    {
        var author = await CreateTestUser($"{name}-{Guid.NewGuid():N}@test.com", Password);
        var model = await SeedCatalogModelAsync(author, name, isPublic, isFederated, DateTime.UtcNow);
        var bytes = payload ?? Encoding.UTF8.GetBytes("file");
        var storage = ServiceScope.ServiceProvider.GetRequiredService<IStorageService>();
        await using var stream = new MemoryStream(bytes);
        var key = await storage.UploadAsync($"catalog/{Guid.NewGuid():N}.stl", stream, "model/stl");
        var file = new ModelFile
        {
            Id = Guid.NewGuid(),
            ModelId = model.Id,
            Name = "gear.stl",
            Path = key,
            Size = bytes.Length,
            MimeType = "model/stl",
            CreatedById = author.Id,
            CreatedAt = DateTime.UtcNow
        };
        DbContext.ModelFiles.Add(file);
        await DbContext.SaveChangesAsync();
        return (model, file);
    }
}
