using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Persistence;
using PolyBucket.Storage;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.Services;

public class FederationImportServiceTests
{
    private const string LocalSecret = "import-service-local-secret-at-least-32-chars-001";

    [Fact(DisplayName = "Import copies remote files into local storage with Bearer auth, sets ThumbnailUrl and ModelFiles, and runs without HttpContext.")]
    public async Task ImportFromCatalogModel_BackgroundWithoutHttpContext_CopiesFilesAndLinksStagedModel()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var plainPeerToken = "remote-peer-token";
        var encryptedPeerToken = await tokenService.EncryptTokenAsync(plainPeerToken);

        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);

        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer B",
            BaseUrl = "https://peer-b.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = encryptedPeerToken
        };
        var remoteModelId = Guid.NewGuid();
        var staged = new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            RemoteModelName = "Gear",
            SyncStatus = ModelSyncStatus.Pending
        };
        context.FederatedInstances.Add(instance);
        context.FederatedModels.Add(staged);
        await context.SaveChangesAsync();

        var stlFileId = Guid.NewGuid().ToString();
        var thumbFileId = Guid.NewGuid().ToString();
        var catalogModel = new CatalogModelDto
        {
            Id = remoteModelId.ToString(),
            Name = "Gear",
            Description = "Printed gear",
            License = "MIT",
            Author = new CatalogAuthorDto { Id = "author-1", Username = "maker" },
            Files = new List<CatalogModelFileDto>
            {
                new() { Id = stlFileId, Name = "gear.stl", Size = 12, MimeType = "model/stl", IsThumbnail = false },
                new() { Id = thumbFileId, Name = "preview.png", Size = 8, MimeType = "image/png", IsThumbnail = true }
            }
        };

        var filePayloads = new Dictionary<string, byte[]>
        {
            [$"/federation/catalog/models/{remoteModelId}/files/{stlFileId}"] = Encoding.UTF8.GetBytes("solid gear!!"),
            [$"/federation/catalog/models/{remoteModelId}/files/{thumbFileId}"] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }
        };
        var handler = new FileDownloadStubHandler(filePayloads);

        var uploadedKeys = new List<string>();
        var storage = new Mock<IStorageService>();
        storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, Stream, string, CancellationToken>((key, _, _, _) => uploadedKeys.Add(key))
            .ReturnsAsync((string key, Stream _, string _, CancellationToken _) => key);

        var service = CreateImportService(context, tokenService, storage.Object, handler);

        // Act
        var model = await service.ImportFromCatalogModelAsync(instance, staged, catalogModel, Guid.Empty);

        // Assert
        model.IsFederated.ShouldBeTrue();
        model.Files.Count.ShouldBe(2);
        model.ThumbnailUrl.ShouldBe($"models/{model.Id}/preview.png");
        model.FileUrl.ShouldBe($"models/{model.Id}/gear.stl");
        uploadedKeys.Count.ShouldBe(2);
        handler.SeenAuthHeaders.ShouldAllBe(h => h == $"Bearer {plainPeerToken}");

        var reloadedStaged = await context.FederatedModels.SingleAsync(m => m.Id == staged.Id);
        reloadedStaged.LocalModelId.ShouldBe(model.Id);
        reloadedStaged.HasLocalCache.ShouldBeTrue();
        reloadedStaged.CachedFileSize.ShouldBe(20);
        reloadedStaged.SyncError.ShouldBeNull();
    }

    [Fact(DisplayName = "Import attaches peer categories and tags to the local model.")]
    public async Task ImportFromCatalogModel_WithCategoriesAndTags_LinksMetadata()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var encryptedPeerToken = await tokenService.EncryptTokenAsync("peer-jwt");
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer B",
            BaseUrl = "https://peer-b.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = encryptedPeerToken
        };
        var remoteModelId = Guid.NewGuid();
        var staged = new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            RemoteModelName = "Gear",
            SyncStatus = ModelSyncStatus.Pending
        };
        context.FederatedInstances.Add(instance);
        context.Categories.Add(new Category { Id = Guid.NewGuid(), Name = "Tools" });
        await context.SaveChangesAsync();
        context.FederatedModels.Add(staged);
        await context.SaveChangesAsync();

        var fileId = Guid.NewGuid().ToString();
        var catalogModel = new CatalogModelDto
        {
            Id = remoteModelId.ToString(),
            Name = "Gear",
            Author = new CatalogAuthorDto { Id = "author-1", Username = "maker" },
            Categories = ["Tools", "Gadgets"],
            Tags = ["gear", "printable"],
            Files =
            [
                new CatalogModelFileDto { Id = fileId, Name = "gear.stl", Size = 4, MimeType = "model/stl" }
            ]
        };
        var handler = new FileDownloadStubHandler(new Dictionary<string, byte[]>
        {
            [$"/federation/catalog/models/{remoteModelId}/files/{fileId}"] = Encoding.UTF8.GetBytes("mesh")
        });
        var storage = new Mock<IStorageService>();
        storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, Stream _, string _, CancellationToken _) => key);
        var service = CreateImportService(context, tokenService, storage.Object, handler);

        // Act
        var model = await service.ImportFromCatalogModelAsync(instance, staged, catalogModel, Guid.Empty);

        // Assert
        model.Categories.Select(c => c.Name).OrderBy(n => n).ShouldBe(["Gadgets", "Tools"]);
        model.Tags.Select(t => t.Name).OrderBy(n => n).ShouldBe(["gear", "printable"]);
        (await context.Categories.CountAsync(c => c.Name == "Tools")).ShouldBe(1);
    }

    [Fact(DisplayName = "Import applies moderation so a review-required site keeps the copy non-public.")]
    public async Task ImportFromCatalogModel_WithModerationReview_KeepsModelNonPublic()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var encryptedPeerToken = await tokenService.EncryptTokenAsync("peer-jwt");
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer B",
            BaseUrl = "https://peer-b.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = encryptedPeerToken
        };
        var remoteModelId = Guid.NewGuid();
        var staged = new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            RemoteModelName = "Gear",
            SyncStatus = ModelSyncStatus.Pending
        };
        context.FederatedInstances.Add(instance);
        context.FederatedModels.Add(staged);
        await context.SaveChangesAsync();

        var fileId = Guid.NewGuid().ToString();
        var catalogModel = new CatalogModelDto
        {
            Id = remoteModelId.ToString(),
            Name = "Gear",
            Author = new CatalogAuthorDto { Id = "author-1", Username = "maker" },
            Files =
            [
                new CatalogModelFileDto { Id = fileId, Name = "gear.stl", Size = 4, MimeType = "model/stl" }
            ]
        };
        var handler = new FileDownloadStubHandler(new Dictionary<string, byte[]>
        {
            [$"/federation/catalog/models/{remoteModelId}/files/{fileId}"] = Encoding.UTF8.GetBytes("mesh")
        });
        var storage = new Mock<IStorageService>();
        storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, Stream _, string _, CancellationToken _) => key);

        var moderation = new Mock<IModelModerationEnqueueService>();
        moderation.Setup(m => m.ApplyModerationStateForNewModelAsync(It.IsAny<Model>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns((Model model, Guid _, CancellationToken _) =>
            {
                model.IsPublic = false;
                return Task.CompletedTask;
            });

        var service = CreateImportService(context, tokenService, storage.Object, handler, moderation.Object);

        // Act
        var model = await service.ImportFromCatalogModelAsync(instance, staged, catalogModel, Guid.Empty);

        // Assert
        model.IsPublic.ShouldBeFalse();
        moderation.Verify(m => m.ApplyModerationStateForNewModelAsync(It.IsAny<Model>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "Import validates model creation quota without the per-user limit.")]
    public async Task ImportFromCatalogModel_UsesSiteQuotaOnly()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var encryptedPeerToken = await tokenService.EncryptTokenAsync("peer-jwt");
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer B",
            BaseUrl = "https://peer-b.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = encryptedPeerToken
        };
        var remoteModelId = Guid.NewGuid();
        var staged = new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            RemoteModelName = "Gear",
            SyncStatus = ModelSyncStatus.Pending
        };
        context.FederatedInstances.Add(instance);
        context.FederatedModels.Add(staged);
        await context.SaveChangesAsync();

        var fileId = Guid.NewGuid().ToString();
        var catalogModel = new CatalogModelDto
        {
            Id = remoteModelId.ToString(),
            Name = "Gear",
            Author = new CatalogAuthorDto { Id = "author-1", Username = "maker" },
            Files =
            [
                new CatalogModelFileDto { Id = fileId, Name = "gear.stl", Size = 4, MimeType = "model/stl" }
            ]
        };
        var handler = new FileDownloadStubHandler(new Dictionary<string, byte[]>
        {
            [$"/federation/catalog/models/{remoteModelId}/files/{fileId}"] = Encoding.UTF8.GetBytes("mesh")
        });
        var storage = new Mock<IStorageService>();
        storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, Stream _, string _, CancellationToken _) => key);

        var featurePolicy = CreateAllowedFeaturePolicy();
        var service = CreateImportService(context, tokenService, storage.Object, handler, featurePolicy: featurePolicy.Object);

        // Act
        await service.ImportFromCatalogModelAsync(instance, staged, catalogModel, Guid.Empty);

        // Assert
        featurePolicy.Verify(p => p.ValidateModelCreationQuotaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>(), false), Times.Once);
    }

    [Fact(DisplayName = "Import throws when the site-wide model limit is reached.")]
    public async Task ImportFromCatalogModel_SiteLimitReached_Throws()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var encryptedPeerToken = await tokenService.EncryptTokenAsync("peer-jwt");
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer B",
            BaseUrl = "https://peer-b.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = encryptedPeerToken
        };
        var remoteModelId = Guid.NewGuid();
        var staged = new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            RemoteModelName = "Gear",
            SyncStatus = ModelSyncStatus.Pending
        };
        context.FederatedInstances.Add(instance);
        context.FederatedModels.Add(staged);
        await context.SaveChangesAsync();

        var catalogModel = new CatalogModelDto
        {
            Id = remoteModelId.ToString(),
            Name = "Gear",
            Author = new CatalogAuthorDto { Id = "author-1", Username = "maker" },
            Files = []
        };
        var featurePolicy = new Mock<ISiteModelFeaturePolicy>();
        featurePolicy.Setup(p => p.ValidateModelCreationQuotaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>(), false))
            .ReturnsAsync(ModelCreationQuotaOutcome.SiteLimit());
        var service = CreateImportService(context, tokenService, new Mock<IStorageService>().Object, new NotFoundHandler(), featurePolicy: featurePolicy.Object);

        // Act
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            service.ImportFromCatalogModelAsync(instance, staged, catalogModel, Guid.Empty));

        // Assert
        error.Message.ShouldContain("site-wide");
    }

    [Fact(DisplayName = "Import deletes already-uploaded storage keys and records SyncError when a subsequent file upload fails.")]
    public async Task ImportFromCatalogModel_UploadFailure_RollsBackUploadedKeys()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var encryptedPeerToken = await tokenService.EncryptTokenAsync("peer-jwt");

        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);

        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer B",
            BaseUrl = "https://peer-b.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = encryptedPeerToken
        };
        var remoteModelId = Guid.NewGuid();
        var staged = new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            RemoteModelName = "Broken",
            SyncStatus = ModelSyncStatus.Pending
        };
        context.FederatedInstances.Add(instance);
        context.FederatedModels.Add(staged);
        await context.SaveChangesAsync();

        var file1Id = Guid.NewGuid().ToString();
        var file2Id = Guid.NewGuid().ToString();
        var catalogModel = new CatalogModelDto
        {
            Id = remoteModelId.ToString(),
            Name = "Broken",
            Author = new CatalogAuthorDto { Id = "author-1", Username = "maker" },
            Files = new List<CatalogModelFileDto>
            {
                new() { Id = file1Id, Name = "first.stl", Size = 5, MimeType = "model/stl" },
                new() { Id = file2Id, Name = "second.stl", Size = 5, MimeType = "model/stl" }
            }
        };

        var filePayloads = new Dictionary<string, byte[]>
        {
            [$"/federation/catalog/models/{remoteModelId}/files/{file1Id}"] = Encoding.UTF8.GetBytes("hello"),
            [$"/federation/catalog/models/{remoteModelId}/files/{file2Id}"] = Encoding.UTF8.GetBytes("world")
        };
        var handler = new FileDownloadStubHandler(filePayloads);

        var uploadAttempt = 0;
        var deletedKeys = new List<string>();
        var storage = new Mock<IStorageService>();
        storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string key, Stream _, string _, CancellationToken _) =>
            {
                uploadAttempt++;
                if (uploadAttempt == 2)
                {
                    throw new IOException("Storage write failed");
                }
                return Task.FromResult(key);
            });
        storage.Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((key, _) => deletedKeys.Add(key))
            .Returns(Task.CompletedTask);

        var service = CreateImportService(context, tokenService, storage.Object, handler);

        // Act
        await Should.ThrowAsync<IOException>(() =>
            service.ImportFromCatalogModelAsync(instance, staged, catalogModel, Guid.Empty));

        // Assert
        deletedKeys.Count.ShouldBe(1);
        deletedKeys.Single().ShouldEndWith("/first.stl");

        var reloadedStaged = await context.FederatedModels.SingleAsync(m => m.Id == staged.Id);
        reloadedStaged.SyncStatus.ShouldBe(ModelSyncStatus.Failed);
        reloadedStaged.SyncError.ShouldNotBeNull();
        reloadedStaged.SyncError!.ShouldContain("Storage write failed");
        (await context.Models.CountAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "ImportModel throws when the federated instance does not exist.")]
    public async Task ImportModel_MissingInstance_Throws()
    {
        // Arrange
        var (service, _, repository) = CreateImportModelHarness(new NotFoundHandler(), importEnabled: true);
        repository.Setup(r => r.GetFederatedInstanceAsync(It.IsAny<Guid>())).ReturnsAsync((FederatedInstance?)null);

        // Act
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            service.ImportModelAsync(Guid.NewGuid().ToString(), Guid.NewGuid().ToString(), Guid.NewGuid()));

        // Assert
        error.Message.ShouldContain("not found");
    }

    [Fact(DisplayName = "ImportModel throws when the instance is inactive or has no peer token.")]
    public async Task ImportModel_InactiveOrMissingToken_Throws()
    {
        // Arrange
        var pending = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://peer.example.com",
            Status = FederationStatus.Pending,
            IsEnabled = true,
            TheirToken = "token"
        };
        var (pendingService, _, pendingRepo) = CreateImportModelHarness(new NotFoundHandler(), importEnabled: true);
        pendingRepo.Setup(r => r.GetFederatedInstanceAsync(pending.Id)).ReturnsAsync(pending);

        var active = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://peer.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = null
        };
        var (activeService, _, activeRepo) = CreateImportModelHarness(new NotFoundHandler(), importEnabled: true);
        activeRepo.Setup(r => r.GetFederatedInstanceAsync(active.Id)).ReturnsAsync(active);

        // Act
        var pendingError = await Should.ThrowAsync<InvalidOperationException>(() =>
            pendingService.ImportModelAsync(pending.Id.ToString(), Guid.NewGuid().ToString(), Guid.NewGuid()));
        var tokenError = await Should.ThrowAsync<InvalidOperationException>(() =>
            activeService.ImportModelAsync(active.Id.ToString(), Guid.NewGuid().ToString(), Guid.NewGuid()));

        // Assert
        pendingError.Message.ShouldContain("not active or missing a peer token");
        tokenError.Message.ShouldContain("not active or missing a peer token");
    }

    [Fact(DisplayName = "ImportModel returns the existing local copy without calling the peer when the remote model was already imported.")]
    public async Task ImportModel_AlreadyImported_ReturnsExistingCopy()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://peer.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = await tokenService.EncryptTokenAsync("peer-jwt")
        };
        var remoteModelId = Guid.NewGuid().ToString();
        var (service, context, repository) = CreateImportModelHarness(new NotFoundHandler(), importEnabled: true, tokenService);
        repository.Setup(r => r.GetFederatedInstanceAsync(instance.Id)).ReturnsAsync(instance);
        var existing = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Existing",
            RemoteInstanceId = instance.Id.ToString(),
            RemoteModelId = remoteModelId,
            IsFederated = true,
            CreatedAt = DateTime.UtcNow
        };
        context.Models.Add(existing);
        await context.SaveChangesAsync();

        // Act
        var first = await service.ImportModelAsync(instance.Id.ToString(), remoteModelId, Guid.NewGuid());
        var second = await service.ImportModelAsync(instance.Id.ToString(), remoteModelId, Guid.NewGuid());

        // Assert
        first.Id.ShouldBe(existing.Id);
        second.Id.ShouldBe(existing.Id);
        (await context.Models.CountAsync(m => m.RemoteModelId == remoteModelId)).ShouldBe(1);
    }

    [Fact(DisplayName = "ImportModel links a staged row that has no local copy to the existing copy.")]
    public async Task ImportModel_AlreadyImported_LinksStagedRow()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://peer.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = await tokenService.EncryptTokenAsync("peer-jwt")
        };
        var remoteModelId = Guid.NewGuid();
        var (service, context, repository) = CreateImportModelHarness(new NotFoundHandler(), importEnabled: true, tokenService);
        repository.Setup(r => r.GetFederatedInstanceAsync(instance.Id)).ReturnsAsync(instance);
        var existing = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Existing",
            RemoteInstanceId = instance.Id.ToString(),
            RemoteModelId = remoteModelId.ToString(),
            IsFederated = true,
            CreatedAt = DateTime.UtcNow
        };
        var staged = new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            SyncStatus = ModelSyncStatus.Synced
        };
        context.Models.Add(existing);
        context.FederatedModels.Add(staged);
        await context.SaveChangesAsync();

        // Act
        var model = await service.ImportModelAsync(instance.Id.ToString(), remoteModelId.ToString(), Guid.NewGuid());

        // Assert
        model.Id.ShouldBe(existing.Id);
        (await context.FederatedModels.SingleAsync(m => m.Id == staged.Id)).LocalModelId.ShouldBe(existing.Id);
    }

    [Fact(DisplayName = "Refresh re-enqueues moderation when the peer metadata changes, so a review-required site hides the copy again.")]
    public async Task RefreshImportedModel_ChangedMetadata_ReenqueuesModeration()
    {
        // Arrange
        var fixture = await CreateRefreshFixtureAsync(localIsPublic: true);
        fixture.Moderation
            .Setup(m => m.ApplyModerationStateForNewModelAsync(It.IsAny<Model>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns((Model model, Guid _, CancellationToken _) =>
            {
                model.IsPublic = false;
                return Task.CompletedTask;
            });

        // Act
        var refreshed = await fixture.Service.RefreshImportedModelAsync(
            fixture.Instance,
            fixture.Staged,
            fixture.CatalogModel,
            Guid.NewGuid());

        // Assert
        refreshed.Id.ShouldBe(fixture.LocalModel.Id);
        refreshed.Name.ShouldBe("Gear v2");
        refreshed.IsPublic.ShouldBeFalse();
        fixture.Moderation.Verify(
            m => m.ApplyModerationStateForNewModelAsync(
                It.Is<Model>(model => model.Id == fixture.LocalModel.Id),
                fixture.LocalModel.AuthorId,
                It.IsAny<CancellationToken>()),
            Times.Once);
        (await fixture.Context.Models.SingleAsync(m => m.Id == fixture.LocalModel.Id)).IsPublic.ShouldBeFalse();
    }

    [Fact(DisplayName = "Refresh keeps the copy public when moderation auto-approves it, including a copy that was hidden before.")]
    public async Task RefreshImportedModel_ModerationApproves_CopyIsPublic()
    {
        // Arrange
        var fixture = await CreateRefreshFixtureAsync(localIsPublic: false);
        fixture.Moderation
            .Setup(m => m.ApplyModerationStateForNewModelAsync(It.IsAny<Model>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns((Model model, Guid _, CancellationToken _) =>
            {
                model.IsPublic = true;
                return Task.CompletedTask;
            });

        // Act
        var refreshed = await fixture.Service.RefreshImportedModelAsync(
            fixture.Instance,
            fixture.Staged,
            fixture.CatalogModel,
            Guid.NewGuid());

        // Assert
        refreshed.IsPublic.ShouldBeTrue();
        fixture.Moderation.Verify(
            m => m.ApplyModerationStateForNewModelAsync(It.IsAny<Model>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "Refresh does not make a hidden copy public without moderation.")]
    public async Task RefreshImportedModel_ModerationDoesNotApprove_CopyStaysHidden()
    {
        // Arrange
        var fixture = await CreateRefreshFixtureAsync(localIsPublic: false);

        // Act
        var refreshed = await fixture.Service.RefreshImportedModelAsync(
            fixture.Instance,
            fixture.Staged,
            fixture.CatalogModel,
            Guid.NewGuid());

        // Assert
        refreshed.IsPublic.ShouldBeFalse();
    }

    [Fact(DisplayName = "Refresh does not enqueue moderation when the download fails.")]
    public async Task RefreshImportedModel_DownloadFails_SkipsModeration()
    {
        // Arrange
        var fixture = await CreateRefreshFixtureAsync(localIsPublic: true, serveFiles: false);

        // Act
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            fixture.Service.RefreshImportedModelAsync(
                fixture.Instance,
                fixture.Staged,
                fixture.CatalogModel,
                Guid.NewGuid()));

        // Assert
        error.Message.ShouldNotBeNullOrWhiteSpace();
        fixture.Moderation.Verify(
            m => m.ApplyModerationStateForNewModelAsync(It.IsAny<Model>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        (await fixture.Context.FederatedModels.SingleAsync(m => m.Id == fixture.Staged.Id)).SyncStatus.ShouldBe(ModelSyncStatus.Failed);
    }

    private sealed record RefreshFixture(
        FederationImportService Service,
        PolyBucketDbContext Context,
        Mock<IModelModerationEnqueueService> Moderation,
        FederatedInstance Instance,
        FederatedModel Staged,
        Model LocalModel,
        CatalogModelDto CatalogModel);

    private static async Task<RefreshFixture> CreateRefreshFixtureAsync(bool localIsPublic, bool serveFiles = true)
    {
        var tokenService = CreateTokenService(LocalSecret);
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer B",
            BaseUrl = "https://peer-b.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = await tokenService.EncryptTokenAsync("peer-jwt")
        };
        var remoteModelId = Guid.NewGuid();
        var localModel = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Gear",
            IsFederated = true,
            IsPublic = localIsPublic,
            AuthorId = Guid.NewGuid(),
            RemoteInstanceId = instance.Id.ToString(),
            RemoteModelId = remoteModelId.ToString(),
            CreatedAt = DateTime.UtcNow
        };
        localModel.Files.Add(new ModelFile
        {
            Id = Guid.NewGuid(),
            ModelId = localModel.Id,
            Name = "gear.stl",
            Path = $"models/{localModel.Id}/gear.stl"
        });
        var staged = new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteModelId,
            LocalModelId = localModel.Id,
            SyncStatus = ModelSyncStatus.Synced
        };
        context.FederatedInstances.Add(instance);
        context.Models.Add(localModel);
        context.FederatedModels.Add(staged);
        await context.SaveChangesAsync();

        var fileId = Guid.NewGuid().ToString();
        var catalogModel = new CatalogModelDto
        {
            Id = remoteModelId.ToString(),
            Name = "Gear v2",
            Author = new CatalogAuthorDto { Id = "author-1", Username = "maker" },
            Files =
            [
                new CatalogModelFileDto { Id = fileId, Name = "gear-v2.stl", Size = 4, MimeType = "model/stl" }
            ]
        };
        var payloads = serveFiles
            ? new Dictionary<string, byte[]>
            {
                [$"/federation/catalog/models/{remoteModelId}/files/{fileId}"] = Encoding.UTF8.GetBytes("mesh")
            }
            : new Dictionary<string, byte[]>();
        var storage = new Mock<IStorageService>();
        storage.Setup(s => s.UploadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, Stream _, string _, CancellationToken _) => key);
        var moderation = new Mock<IModelModerationEnqueueService>();
        var service = CreateImportService(context, tokenService, storage.Object, new FileDownloadStubHandler(payloads), moderation.Object);

        return new RefreshFixture(service, context, moderation, instance, staged, localModel, catalogModel);
    }

    [Fact(DisplayName = "ImportModel throws when the remote catalog does not contain the model.")]
    public async Task ImportModel_RemoteModelMissing_Throws()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://peer.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = await tokenService.EncryptTokenAsync("peer-jwt")
        };
        var remoteModelId = Guid.NewGuid();
        var (service, _, repository) = CreateImportModelHarness(new NotFoundHandler(), importEnabled: true, tokenService);
        repository.Setup(r => r.GetFederatedInstanceAsync(instance.Id)).ReturnsAsync(instance);

        // Act
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            service.ImportModelAsync(instance.Id.ToString(), remoteModelId.ToString(), Guid.NewGuid()));

        // Assert
        error.Message.ShouldContain("was not found in peer catalog");
    }

    [Fact(DisplayName = "ImportModel fetches one model from the single-model peer endpoint and does not page the full catalog.")]
    public async Task ImportModel_FetchesSingleModel_DoesNotPageCatalog()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://peer.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = await tokenService.EncryptTokenAsync("peer-jwt")
        };
        var remoteModelId = Guid.NewGuid();
        var json = "{" +
            $"\"id\":\"{remoteModelId}\",\"name\":\"Gear\",\"description\":\"Remote\"," +
            "\"author\":{\"id\":\"author-1\",\"username\":\"maker\"}," +
            "\"license\":\"MIT\",\"categories\":[],\"tags\":[],\"files\":[]," +
            "\"createdAt\":\"2026-01-01T00:00:00Z\",\"updatedAt\":\"2026-01-02T00:00:00Z\"}";
        var handler = new StaticBodyHandler(json);
        var (service, context, repository) = CreateImportModelHarness(handler, importEnabled: true, tokenService);
        repository.Setup(r => r.GetFederatedInstanceAsync(instance.Id)).ReturnsAsync(instance);

        // Act
        var model = await service.ImportModelAsync(instance.Id.ToString(), remoteModelId.ToString(), Guid.NewGuid());

        // Assert
        model.Name.ShouldBe("Gear");
        model.IsFederated.ShouldBeTrue();
        handler.SeenUris.ShouldBe([$"/federation/catalog/models/{remoteModelId}"]);
        handler.SeenAuthHeaders.ShouldBe(["Bearer peer-jwt"]);
        (await context.Models.CountAsync(m => m.RemoteModelId == remoteModelId.ToString())).ShouldBe(1);
    }

    [Fact(DisplayName = "ImportModel throws with the peer status code when the single-model endpoint fails.")]
    public async Task ImportModel_PeerReturnsServerError_Throws()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer",
            BaseUrl = "https://peer.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = await tokenService.EncryptTokenAsync("peer-jwt")
        };
        var handler = new StaticBodyHandler("{}", HttpStatusCode.InternalServerError);
        var (service, _, repository) = CreateImportModelHarness(handler, importEnabled: true, tokenService);
        repository.Setup(r => r.GetFederatedInstanceAsync(instance.Id)).ReturnsAsync(instance);

        // Act
        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            service.ImportModelAsync(instance.Id.ToString(), Guid.NewGuid().ToString(), Guid.NewGuid()));

        // Assert
        error.Message.ShouldContain("HTTP 500");
    }

    [Fact(DisplayName = "ImportModel throws when model import is disabled on the site.")]
    public async Task ImportModel_ImportDisabled_Throws()
    {
        // Arrange
        var (service, _, _) = CreateImportModelHarness(new NotFoundHandler(), importEnabled: false);

        // Act
        var error = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
            service.ImportModelAsync(Guid.NewGuid().ToString(), Guid.NewGuid().ToString(), Guid.NewGuid()));

        // Assert
        error.Message.ShouldContain("Model import is disabled");
    }

    private static (
        FederationImportService Service,
        PolyBucketDbContext Context,
        Mock<IFederationRepository> Repository) CreateImportModelHarness(
        HttpMessageHandler handler,
        bool importEnabled,
        IFederationTokenService? tokenService = null)
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new PolyBucketDbContext(options);
        var repository = new Mock<IFederationRepository>();
        var httpContextAccessor = new Mock<IHttpContextAccessor>();
        httpContextAccessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);

        var featurePolicy = CreateAllowedFeaturePolicy();

        var advancedPolicy = new Mock<ISiteModelAdvancedPolicy>();
        advancedPolicy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelImport = importEnabled });

        var compressionPolicy = new Mock<ISiteUploadCompressionPolicy>();
        compressionPolicy.Setup(p => p.ShouldCompressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var moderation = new Mock<IModelModerationEnqueueService>();

        var service = new FederationImportService(
            repository.Object,
            context,
            httpContextAccessor.Object,
            new SingleClientFactory(new HttpClient(handler)),
            tokenService ?? CreateTokenService(LocalSecret),
            new Mock<IStorageService>().Object,
            featurePolicy.Object,
            advancedPolicy.Object,
            compressionPolicy.Object,
            moderation.Object);

        return (service, context, repository);
    }

    private sealed class NotFoundHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private sealed class StaticBodyHandler(string json, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public List<string> SeenUris { get; } = new();

        public List<string?> SeenAuthHeaders { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            SeenUris.Add(request.RequestUri!.PathAndQuery);
            SeenAuthHeaders.Add(request.Headers.Authorization?.ToString());
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }

    private static FederationImportService CreateImportService(
        PolyBucketDbContext context,
        IFederationTokenService tokenService,
        IStorageService storageService,
        HttpMessageHandler handler,
        IModelModerationEnqueueService? moderationEnqueueService = null,
        ISiteModelFeaturePolicy? featurePolicy = null)
    {
        var federationRepo = new Mock<IFederationRepository>();
        var httpContextAccessor = new Mock<IHttpContextAccessor>();
        httpContextAccessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);

        var featurePolicyMock = featurePolicy ?? CreateAllowedFeaturePolicy().Object;

        var advancedPolicy = new Mock<ISiteModelAdvancedPolicy>();
        advancedPolicy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelImport = true });

        var compressionPolicy = new Mock<ISiteUploadCompressionPolicy>();
        compressionPolicy.Setup(p => p.ShouldCompressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var moderation = moderationEnqueueService ?? new Mock<IModelModerationEnqueueService>().Object;

        return new FederationImportService(
            federationRepo.Object,
            context,
            httpContextAccessor.Object,
            new SingleClientFactory(new HttpClient(handler)),
            tokenService,
            storageService,
            featurePolicyMock,
            advancedPolicy.Object,
            compressionPolicy.Object,
            moderation);
    }

    private static Mock<ISiteModelFeaturePolicy> CreateAllowedFeaturePolicy()
    {
        var featurePolicy = new Mock<ISiteModelFeaturePolicy>();
        featurePolicy.Setup(p => p.ValidateModelCreationQuotaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync(ModelCreationQuotaOutcome.Allowed);
        return featurePolicy;
    }

    private static FederationTokenService CreateTokenService(string secret)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AppSettings:Security:JwtSecret"] = secret
            })
            .Build();
        return new FederationTokenService(config);
    }

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            name.ShouldBe(FederationWellKnownClient.HttpClientName);
            return client;
        }
    }

    private sealed class FileDownloadStubHandler(Dictionary<string, byte[]> files) : HttpMessageHandler
    {
        public List<string?> SeenAuthHeaders { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            SeenAuthHeaders.Add(request.Headers.Authorization?.ToString());
            if (files.TryGetValue(request.RequestUri!.AbsolutePath, out var bytes))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(bytes)
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
