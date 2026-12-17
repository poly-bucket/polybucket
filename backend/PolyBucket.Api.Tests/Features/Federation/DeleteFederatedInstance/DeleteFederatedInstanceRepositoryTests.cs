using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.Federation.DeleteFederatedInstance.Repository;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using PolyBucket.Storage;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Federation.DeleteFederatedInstance;

public class DeleteFederatedInstanceRepositoryTests
{
    private readonly Mock<IStorageService> _storage = new();

    [Fact(DisplayName = "Delete removes the stored objects of each local copy once.")]
    public async Task Delete_WithLocalCopy_DeletesDistinctStorageKeys()
    {
        // Arrange
        using var context = CreateContext();
        var instance = await SeedInstanceAsync(context);
        var shadow = await SeedShadowUserAsync(context, "maker@peer-a.example.com");
        var model = await SeedLocalCopyAsync(context, instance, shadow, "models/a/gear.stl", "models/a/preview.png");
        model.FileUrl = "models/a/gear.stl";
        model.ThumbnailUrl = "models/a/preview.png";
        await context.SaveChangesAsync();
        var repository = new DeleteFederatedInstanceRepository(context, _storage.Object);

        // Act
        await repository.DeleteAsync(instance.Id);

        // Assert
        _storage.Verify(s => s.DeleteAsync("models/a/gear.stl", It.IsAny<CancellationToken>()), Times.Once);
        _storage.Verify(s => s.DeleteAsync("models/a/preview.png", It.IsAny<CancellationToken>()), Times.Once);
        _storage.VerifyNoOtherCalls();
    }

    [Fact(DisplayName = "Delete still removes the models and the peer when a storage delete fails.")]
    public async Task Delete_StorageFails_StillDeletesDatabaseRows()
    {
        // Arrange
        using var context = CreateContext();
        var instance = await SeedInstanceAsync(context);
        var shadow = await SeedShadowUserAsync(context, "maker@peer-a.example.com");
        var model = await SeedLocalCopyAsync(context, instance, shadow, "models/a/gear.stl");
        _storage.Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FileNotFoundException("missing"));
        var repository = new DeleteFederatedInstanceRepository(context, _storage.Object);

        // Act
        await repository.DeleteAsync(instance.Id);

        // Assert
        (await context.Models.AnyAsync(m => m.Id == model.Id)).ShouldBeFalse();
        (await context.FederatedInstances.AnyAsync(i => i.Id == instance.Id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "Delete removes a shadow account that has no remaining models.")]
    public async Task Delete_OrphanShadowAccount_RemovesAccount()
    {
        // Arrange
        using var context = CreateContext();
        var instance = await SeedInstanceAsync(context);
        var shadow = await SeedShadowUserAsync(context, "maker@peer-a.example.com");
        await SeedLocalCopyAsync(context, instance, shadow, "models/a/gear.stl");
        var repository = new DeleteFederatedInstanceRepository(context, _storage.Object);

        // Act
        await repository.DeleteAsync(instance.Id);

        // Assert
        (await context.Users.AnyAsync(u => u.Id == shadow.Id)).ShouldBeFalse();
    }

    [Fact(DisplayName = "Delete keeps a shadow account that still owns a local copy from another peer.")]
    public async Task Delete_SharedShadowAccount_KeepsAccountAndOtherModel()
    {
        // Arrange
        using var context = CreateContext();
        var deletedPeer = await SeedInstanceAsync(context, "Peer A");
        var otherPeer = await SeedInstanceAsync(context, "Peer B");
        var shadow = await SeedShadowUserAsync(context, "maker@shared.example.com");
        var deletedCopy = await SeedLocalCopyAsync(context, deletedPeer, shadow, "models/a/gear.stl");
        var keptCopy = await SeedLocalCopyAsync(context, otherPeer, shadow, "models/b/gear.stl");
        var repository = new DeleteFederatedInstanceRepository(context, _storage.Object);

        // Act
        await repository.DeleteAsync(deletedPeer.Id);

        // Assert
        (await context.Models.AnyAsync(m => m.Id == deletedCopy.Id)).ShouldBeFalse();
        (await context.Models.AnyAsync(m => m.Id == keptCopy.Id)).ShouldBeTrue();
        (await context.Users.AnyAsync(u => u.Id == shadow.Id)).ShouldBeTrue();
        _storage.Verify(s => s.DeleteAsync("models/b/gear.stl", It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Delete keeps an author account that can log in.")]
    public async Task Delete_LoginCapableAuthor_KeepsAccount()
    {
        // Arrange
        using var context = CreateContext();
        var instance = await SeedInstanceAsync(context);
        var author = await SeedShadowUserAsync(context, "real@peer-a.example.com");
        author.CanLogin = true;
        await context.SaveChangesAsync();
        await SeedLocalCopyAsync(context, instance, author, "models/a/gear.stl");
        var repository = new DeleteFederatedInstanceRepository(context, _storage.Object);

        // Act
        await repository.DeleteAsync(instance.Id);

        // Assert
        (await context.Users.AnyAsync(u => u.Id == author.Id)).ShouldBeTrue();
    }

    [Fact(DisplayName = "Delete does nothing when the peer does not exist.")]
    public async Task Delete_MissingInstance_DoesNotTouchStorage()
    {
        // Arrange
        using var context = CreateContext();
        var repository = new DeleteFederatedInstanceRepository(context, _storage.Object);

        // Act
        await repository.DeleteAsync(Guid.NewGuid());

        // Assert
        _storage.VerifyNoOtherCalls();
    }

    private static PolyBucketDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PolyBucketDbContext(options);
    }

    private static async Task<FederatedInstance> SeedInstanceAsync(PolyBucketDbContext context, string name = "Peer")
    {
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = name,
            BaseUrl = $"https://{name.Replace(' ', '-').ToLowerInvariant()}.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true
        };
        context.FederatedInstances.Add(instance);
        await context.SaveChangesAsync();
        return instance;
    }

    private static async Task<User> SeedShadowUserAsync(PolyBucketDbContext context, string username)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = username,
            Email = $"federated-{Guid.NewGuid():N}@test.com",
            Salt = string.Empty,
            PasswordHash = string.Empty,
            IsFederated = true,
            CanLogin = false,
            CreatedAt = DateTime.UtcNow
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private static async Task<Model> SeedLocalCopyAsync(
        PolyBucketDbContext context,
        FederatedInstance instance,
        User author,
        params string[] fileKeys)
    {
        var remoteModelId = Guid.NewGuid();
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Imported",
            IsFederated = true,
            IsPublic = true,
            AuthorId = author.Id,
            RemoteInstanceId = instance.Id.ToString(),
            RemoteModelId = remoteModelId.ToString(),
            CreatedAt = DateTime.UtcNow
        };
        foreach (var key in fileKeys)
        {
            model.Files.Add(new ModelFile
            {
                Id = Guid.NewGuid(),
                ModelId = model.Id,
                Name = Path.GetFileName(key),
                Path = key,
                CreatedAt = DateTime.UtcNow
            });
        }

        context.Models.Add(model);
        context.FederatedModels.Add(new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            LocalModelId = model.Id,
            SyncStatus = ModelSyncStatus.Synced
        });
        await context.SaveChangesAsync();
        return model;
    }
}
