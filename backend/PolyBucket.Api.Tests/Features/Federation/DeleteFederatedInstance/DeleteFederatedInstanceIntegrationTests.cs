using System.Net;
using Microsoft.EntityFrameworkCore;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.DeleteFederatedInstance;

[Collection("TestCollection")]
public class DeleteFederatedInstanceIntegrationTests : FederationIntegrationTest
{
    public DeleteFederatedInstanceIntegrationTests(TestCollectionFixture testFixture) : base(testFixture)
    {
    }

    [Fact(DisplayName = "When the caller is anonymous, DELETE a federated instance returns Unauthorized.")]
    public async Task Delete_Anonymous_Returns401()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();

        // Act
        var response = await Factory.CreateClient().DeleteAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "When the caller lacks system settings, DELETE a federated instance returns Forbidden.")]
    public async Task Delete_User_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        using var client = await UserClient("delete-user@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When federation is off, DELETE a federated instance returns Forbidden.")]
    public async Task Delete_FederationOff_Returns403()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync(enabled: false);
        var instance = await SeedInstanceAsync();
        using var client = await AdminClient("delete-off@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "When the instance is unknown, DELETE returns Not Found.")]
    public async Task Delete_Unknown_Returns404()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("delete-missing@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "When the instance id is malformed, DELETE returns Bad Request.")]
    public async Task Delete_MalformedId_Returns400()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        using var client = await AdminClient("delete-bad@test.com");

        // Act
        var response = await client.DeleteAsync("/api/federation/instances/not-a-guid");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "When the instance exists, DELETE returns No Content and removes the row.")]
    public async Task Delete_Existing_Returns204()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        using var client = await AdminClient("delete-admin@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        DbContext.ChangeTracker.Clear();
        (await DbContext.FederatedInstances.AnyAsync(item => item.Id == instance.Id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "When the instance imported local copies, DELETE removes those models and orphan shadow accounts.")]
    public async Task Delete_WithImportedModels_RemovesLocalCopiesAndShadowUser()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var instance = await SeedInstanceAsync();
        var shadowUserId = Guid.NewGuid();
        var localModelId = Guid.NewGuid();
        var remoteModelId = Guid.NewGuid();

        DbContext.Users.Add(new User
        {
            Id = shadowUserId,
            Username = "maker@peer.example.com",
            Email = "federated@test.com",
            Salt = string.Empty,
            PasswordHash = string.Empty,
            IsFederated = true,
            CanLogin = false,
            CreatedAt = DateTime.UtcNow
        });
        DbContext.Models.Add(new Model
        {
            Id = localModelId,
            Name = "Imported",
            IsFederated = true,
            IsPublic = true,
            AuthorId = shadowUserId,
            RemoteInstanceId = instance.Id.ToString(),
            RemoteModelId = remoteModelId.ToString(),
            CreatedAt = DateTime.UtcNow
        });
        DbContext.FederatedModels.Add(new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            LocalModelId = localModelId,
            SyncStatus = ModelSyncStatus.Synced
        });
        await DbContext.SaveChangesAsync();
        using var client = await AdminClient("delete-models@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{instance.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Models.AnyAsync(m => m.Id == localModelId)).ShouldBeFalse();
        (await DbContext.Users.AnyAsync(u => u.Id == shadowUserId)).ShouldBeFalse();
    }

    [Fact(DisplayName = "When a shadow account also owns a copy from another peer, DELETE keeps the account and that copy.")]
    public async Task Delete_SharedShadowAccount_KeepsAccountAndOtherPeerCopy()
    {
        // Arrange
        await ResetStateAsync();
        await EnableFederationAsync();
        var deletedPeer = await SeedInstanceAsync(name: "Deleted Peer");
        var otherPeer = await SeedInstanceAsync(name: "Other Peer", baseUrl: "https://other.example.com");
        var shadowUserId = Guid.NewGuid();
        var deletedCopyId = Guid.NewGuid();
        var keptCopyId = Guid.NewGuid();

        DbContext.Users.Add(new User
        {
            Id = shadowUserId,
            Username = "maker@shared.example.com",
            Email = "federated-shared@test.com",
            Salt = string.Empty,
            PasswordHash = string.Empty,
            IsFederated = true,
            CanLogin = false,
            CreatedAt = DateTime.UtcNow
        });
        foreach (var (modelId, peer) in new[] { (deletedCopyId, deletedPeer), (keptCopyId, otherPeer) })
        {
            var remoteModelId = Guid.NewGuid();
            DbContext.Models.Add(new Model
            {
                Id = modelId,
                Name = "Imported",
                IsFederated = true,
                IsPublic = true,
                AuthorId = shadowUserId,
                RemoteInstanceId = peer.Id.ToString(),
                RemoteModelId = remoteModelId.ToString(),
                CreatedAt = DateTime.UtcNow
            });
            DbContext.FederatedModels.Add(new FederatedModel
            {
                Id = Guid.NewGuid(),
                FederatedInstanceId = peer.Id,
                Direction = FederationDirection.Incoming,
                RemoteModelId = remoteModelId,
                LocalModelId = modelId,
                SyncStatus = ModelSyncStatus.Synced
            });
        }

        await DbContext.SaveChangesAsync();
        using var client = await AdminClient("delete-shared@test.com");

        // Act
        var response = await client.DeleteAsync($"/api/federation/instances/{deletedPeer.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        DbContext.ChangeTracker.Clear();
        (await DbContext.Models.AnyAsync(m => m.Id == deletedCopyId)).ShouldBeFalse();
        (await DbContext.Models.AnyAsync(m => m.Id == keptCopyId)).ShouldBeTrue();
        (await DbContext.Users.AnyAsync(u => u.Id == shadowUserId)).ShouldBeTrue();
        (await DbContext.FederatedInstances.AnyAsync(i => i.Id == otherPeer.Id)).ShouldBeTrue();
    }
}
