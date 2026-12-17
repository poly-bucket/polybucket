using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Api.Features.Federation.ImportFederatedModel.Http;
using PolyBucket.Database.Entities.Federation;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.ImportFederatedModel;

[Collection("TestCollection")]
public class ImportFederatedModelIntegrationTests : FederationIntegrationTest
{
    public ImportFederatedModelIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, POST import returns Unauthorized.")]
    public async Task Import_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();

        // Act
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/federation/models/import", Body(Guid.NewGuid(), Guid.NewGuid()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, POST import returns Forbidden.")]
    public async Task Import_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await UserClient("import-user@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/models/import", Body(Guid.NewGuid(), Guid.NewGuid()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, POST import returns Forbidden.")]
    public async Task Import_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        using var client = await AdminClient("import-off@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/models/import", Body(Guid.NewGuid(), Guid.NewGuid()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When an id is missing, POST import returns Bad Request.")]
    public async Task Import_MissingIds_Return400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("import-bad@test.com");

        // Act
        var missingInstance = await client.PostAsJsonAsync("/api/federation/models/import", new { instanceId = " ", remoteModelId = Guid.NewGuid().ToString() });
        var missingModel = await client.PostAsJsonAsync("/api/federation/models/import", new { instanceId = Guid.NewGuid().ToString(), remoteModelId = " " });

        // Assert
        missingInstance.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        missingModel.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When model import is disabled, POST import returns Forbidden.")]
    public async Task Import_Disabled_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        await SetModelImportEnabledAsync(false);
        var instance = await SeedInstanceAsync(theirToken: await EncryptTokenAsync("peer-jwt"));
        using var client = await AdminClient("import-disabled@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/models/import", Body(instance.Id, Guid.NewGuid()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance is inactive, POST import returns Bad Request.")]
    public async Task Import_Inactive_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        await SetModelImportEnabledAsync(true);
        var instance = await SeedInstanceAsync(status: FederationStatus.Pending, theirToken: await EncryptTokenAsync("peer-jwt"));
        using var client = await AdminClient("import-inactive@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/models/import", Body(instance.Id, Guid.NewGuid()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the remote catalog does not contain the model, POST import returns Bad Request.")]
    public async Task Import_MissingRemote_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        await SetModelImportEnabledAsync(true);
        var instance = await SeedInstanceAsync(theirToken: await EncryptTokenAsync("peer-jwt"));
        using var outbound = UseOutbound((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
        using var client = await AdminClient("import-missing-remote@test.com");

        // Act
        var response = await client.PostAsJsonAsync("/api/federation/models/import", Body(instance.Id, Guid.NewGuid()));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("was not found");
    }

    [Fact(DisplayName = "When the catalog and file download succeed, POST import stores the model, and a second import returns the same local copy.")]
    public async Task Import_Success_ThenDuplicate_ReturnsExistingCopy()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        await SetModelImportEnabledAsync(true);
        var remoteModelId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var instance = await SeedInstanceAsync(theirToken: await EncryptTokenAsync("peer-jwt"));
        using var outbound = UseOutbound((request, _) =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.Contains("/files/", StringComparison.Ordinal))
            {
                return Task.FromResult(Bytes(Encoding.UTF8.GetBytes("solid")));
            }

            if (path.EndsWith($"/federation/catalog/models/{remoteModelId}", StringComparison.Ordinal))
            {
                return Task.FromResult(Json(HttpStatusCode.OK, CatalogModelJson(remoteModelId, "Imported Gear", fileId.ToString(), "gear.stl")));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        });
        using var client = await AdminClient("import-ok@test.com");

        // Act
        var created = await client.PostAsJsonAsync("/api/federation/models/import", Body(instance.Id, remoteModelId));
        var duplicate = await client.PostAsJsonAsync("/api/federation/models/import", Body(instance.Id, remoteModelId));

        // Assert
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        duplicate.StatusCode.ShouldBe(HttpStatusCode.Created);
        var createdBody = await ReadAsync<ImportFederatedModelResponse>(created);
        var duplicateBody = await ReadAsync<ImportFederatedModelResponse>(duplicate);
        duplicateBody.Id.ShouldBe(createdBody.Id);
        DbContext.ChangeTracker.Clear();
        var stored = await DbContext.Models.SingleAsync(model => model.RemoteModelId == remoteModelId.ToString());
        stored.Id.ShouldBe(createdBody.Id);
        stored.IsFederated.ShouldBeTrue();
        stored.Name.ShouldBe("Imported Gear");
    }

    private static object Body(Guid instanceId, Guid remoteModelId) => new
    {
        instanceId = instanceId.ToString(),
        remoteModelId = remoteModelId.ToString()
    };
}
