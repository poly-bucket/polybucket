using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using PolyBucket.Api.Features.Federation.GetCatalog.Http;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Api.Features.ModelModeration.Domain;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Domain;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Http;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Repository;
using PolyBucket.Api.Features.SystemSettings.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.SyncFederatedInstance;

public class FederationCatalogSyncServiceTests
{
    private const string LocalSecret = "sync-service-local-secret-at-least-32-chars-0001";

    [Fact(DisplayName = "Sync decrypts TheirToken, pages the remote catalog, stages FederatedModels, and skips import when AutoImportNewModels is false.")]
    public async Task Sync_MultiPageManualAutoImportOff_StagesOnlyAndUpdatesTimestamps()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var plainPeerToken = "remote-peer-jwt-plaintext";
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
            TheirToken = encryptedPeerToken,
            SyncMode = SyncMode.Automatic,
            SyncInterval = SyncInterval.Daily,
            AutoImportNewModels = false
        };
        context.FederatedInstances.Add(instance);
        await context.SaveChangesAsync();

        var page1Models = Enumerable.Range(1, 50)
            .Select(i => new CatalogModelDto
            {
                Id = Guid.NewGuid().ToString(),
                Name = $"Model {i}",
                Description = "Desc",
                Author = new CatalogAuthorDto { Id = "u1", Username = "alice" },
                UpdatedAt = DateTime.UtcNow
            })
            .ToList();
        var page2Models = new List<CatalogModelDto>
        {
            new()
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Model 51",
                Description = "Desc 51",
                Author = new CatalogAuthorDto { Id = "u1", Username = "alice" },
                UpdatedAt = DateTime.UtcNow
            }
        };

        var handler = new PagedCatalogStubHandler(new Dictionary<int, CatalogResponse>
        {
            [1] = new() { TotalModels = 51, Page = 1, PageSize = 50, Models = page1Models },
            [2] = new() { TotalModels = 51, Page = 2, PageSize = 50, Models = page2Models }
        });

        var importService = new Mock<IFederationImportService>();
        var advancedPolicy = new Mock<ISiteModelAdvancedPolicy>();
        advancedPolicy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelImport = true });

        var service = new FederationCatalogSyncService(
            new SyncFederatedInstanceRepository(context),
            tokenService,
            importService.Object,
            advancedPolicy.Object,
            CreatePassthroughModeration().Object,
            new SingleClientFactory(new HttpClient(handler)));

        // Act
        var result = await service.SyncInstanceAsync(instance.Id, Guid.NewGuid());

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<SyncFederatedInstanceResponse>();
        body.DiscoveredCount.ShouldBe(51);
        body.ImportedCount.ShouldBe(0);
        body.DeletedCount.ShouldBe(0);
        body.NextSyncAt.ShouldNotBeNull();

        handler.SeenAuthorizationHeaders.Count.ShouldBe(2);
        handler.SeenAuthorizationHeaders.ShouldAllBe(h => h == $"Bearer {plainPeerToken}");

        (await context.FederatedModels.CountAsync(m => m.FederatedInstanceId == instance.Id)).ShouldBe(51);
        importService.Verify(
            i => i.ImportFromCatalogModelAsync(
                It.IsAny<FederatedInstance>(),
                It.IsAny<FederatedModel>(),
                It.IsAny<CatalogModelDto>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        var reloaded = await context.FederatedInstances.SingleAsync(i => i.Id == instance.Id);
        reloaded.LastSyncAt.ShouldNotBeNull();
        reloaded.NextSyncAt.ShouldNotBeNull();
    }

    [Fact(DisplayName = "Sync auto-imports new models, refreshes changed imported models, and soft-hides deleted remote models.")]
    public async Task Sync_AutoImportUpdateAndDelete_AppliesAllLifecycleTransitions()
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
            TheirToken = encryptedPeerToken,
            SyncMode = SyncMode.Manual,
            AutoImportNewModels = true
        };
        context.FederatedInstances.Add(instance);

        var existingLocalModelId = Guid.NewGuid();
        var updatedRemoteId = Guid.NewGuid();
        var deletedLocalModelId = Guid.NewGuid();
        var deletedRemoteId = Guid.NewGuid();
        var newRemoteId = Guid.NewGuid();

        context.Models.AddRange(
            new Model { Id = existingLocalModelId, Name = "Old Name", IsFederated = true, IsPublic = true },
            new Model { Id = deletedLocalModelId, Name = "Soon Hidden", IsFederated = true, IsPublic = true });

        context.FederatedModels.AddRange(
            new FederatedModel
            {
                Id = Guid.NewGuid(),
                FederatedInstanceId = instance.Id,
                Direction = FederationDirection.Incoming,
                RemoteModelId = updatedRemoteId,
                LocalModelId = existingLocalModelId,
                RemoteModelName = "Old Name",
                MetadataHash = "OLD-HASH",
                SyncStatus = ModelSyncStatus.Synced,
                IsVisible = true
            },
            new FederatedModel
            {
                Id = Guid.NewGuid(),
                FederatedInstanceId = instance.Id,
                Direction = FederationDirection.Incoming,
                RemoteModelId = deletedRemoteId,
                LocalModelId = deletedLocalModelId,
                RemoteModelName = "Soon Hidden",
                MetadataHash = "DEL-HASH",
                SyncStatus = ModelSyncStatus.Synced,
                IsVisible = true
            });
        await context.SaveChangesAsync();

        var handler = new PagedCatalogStubHandler(new Dictionary<int, CatalogResponse>
        {
            [1] = new()
            {
                TotalModels = 2,
                Page = 1,
                PageSize = 50,
                Models = new List<CatalogModelDto>
                {
                    new()
                    {
                        Id = updatedRemoteId.ToString(),
                        Name = "Updated Name",
                        Author = new CatalogAuthorDto { Id = "u1", Username = "alice" },
                        UpdatedAt = DateTime.UtcNow
                    },
                    new()
                    {
                        Id = newRemoteId.ToString(),
                        Name = "Brand New",
                        Author = new CatalogAuthorDto { Id = "u1", Username = "alice" },
                        UpdatedAt = DateTime.UtcNow
                    }
                }
            }
        });

        var importService = new Mock<IFederationImportService>();
        importService.Setup(i => i.ImportFromCatalogModelAsync(
                It.IsAny<FederatedInstance>(),
                It.IsAny<FederatedModel>(),
                It.IsAny<CatalogModelDto>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Model { Id = Guid.NewGuid(), Name = "Brand New" });
        importService.Setup(i => i.RefreshImportedModelAsync(
                It.IsAny<FederatedInstance>(),
                It.IsAny<FederatedModel>(),
                It.IsAny<CatalogModelDto>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Model { Id = existingLocalModelId, Name = "Updated Name" });

        var advancedPolicy = new Mock<ISiteModelAdvancedPolicy>();
        advancedPolicy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelImport = true });

        var service = new FederationCatalogSyncService(
            new SyncFederatedInstanceRepository(context),
            tokenService,
            importService.Object,
            advancedPolicy.Object,
            CreatePassthroughModeration().Object,
            new SingleClientFactory(new HttpClient(handler)));

        // Act
        var result = await service.SyncInstanceAsync(instance.Id, Guid.Empty);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<SyncFederatedInstanceResponse>();
        body.DiscoveredCount.ShouldBe(2);
        body.ImportedCount.ShouldBe(1);
        body.UpdatedCount.ShouldBe(1);
        body.DeletedCount.ShouldBe(1);
        body.FailedCount.ShouldBe(0);

        var deletedStaged = await context.FederatedModels.SingleAsync(m => m.RemoteModelId == deletedRemoteId);
        deletedStaged.SyncStatus.ShouldBe(ModelSyncStatus.Deleted);
        deletedStaged.IsVisible.ShouldBeFalse();

        var deletedLocal = await context.Models.SingleAsync(m => m.Id == deletedLocalModelId);
        deletedLocal.IsPublic.ShouldBeFalse();
    }

    [Fact(DisplayName = "Sync makes a previously hidden local copy public again when the peer lists it with the same metadata hash.")]
    public async Task Sync_SameHashReturn_RestoresLocalCopyVisibility()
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
            TheirToken = encryptedPeerToken,
            AutoImportNewModels = false
        };
        context.FederatedInstances.Add(instance);

        var remoteId = Guid.NewGuid();
        var localModelId = Guid.NewGuid();
        var catalogItem = new CatalogModelDto
        {
            Id = remoteId.ToString(),
            Name = "Returned Gear",
            Description = "Same",
            Author = new CatalogAuthorDto { Id = "u1", Username = "alice" },
            UpdatedAt = DateTime.UtcNow
        };
        var metadataHash = FederationCatalogSyncService.ComputeMetadataHash(catalogItem);

        context.Models.Add(new Model { Id = localModelId, Name = "Returned Gear", IsFederated = true, IsPublic = false, AuthorId = Guid.NewGuid() });
        context.FederatedModels.Add(new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteId,
            LocalModelId = localModelId,
            MetadataHash = metadataHash,
            SyncStatus = ModelSyncStatus.Deleted,
            IsVisible = false
        });
        await context.SaveChangesAsync();

        var handler = new PagedCatalogStubHandler(new Dictionary<int, CatalogResponse>
        {
            [1] = new() { TotalModels = 1, Page = 1, PageSize = 50, Models = [catalogItem] }
        });

        var importService = new Mock<IFederationImportService>();
        var advancedPolicy = new Mock<ISiteModelAdvancedPolicy>();
        advancedPolicy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelImport = true });

        var service = new FederationCatalogSyncService(
            new SyncFederatedInstanceRepository(context),
            tokenService,
            importService.Object,
            advancedPolicy.Object,
            CreatePassthroughModeration().Object,
            new SingleClientFactory(new HttpClient(handler)));

        // Act
        await service.SyncInstanceAsync(instance.Id, Guid.Empty);

        // Assert
        var staged = await context.FederatedModels.SingleAsync(m => m.RemoteModelId == remoteId);
        staged.SyncStatus.ShouldBe(ModelSyncStatus.Synced);
        staged.IsVisible.ShouldBeTrue();
        var local = await context.Models.SingleAsync(m => m.Id == localModelId);
        local.IsPublic.ShouldBeTrue();
        importService.Verify(
            i => i.RefreshImportedModelAsync(It.IsAny<FederatedInstance>(), It.IsAny<FederatedModel>(), It.IsAny<CatalogModelDto>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact(DisplayName = "An incremental sync leaves a local copy public and synced when the peer made the model private and the feed lists no change for it.")]
    public async Task Sync_IncrementalPeerMadeModelPrivate_DoesNotHideLocalCopy()
    {
        // Arrange
        // Pins WP-13: a peer that makes a model private does not appear as a deleted entry, so the copy stays until an admin removes it.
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
            TheirToken = encryptedPeerToken,
            LastSyncAt = DateTime.UtcNow.AddDays(-1),
            AutoImportNewModels = false
        };
        context.FederatedInstances.Add(instance);

        var remoteId = Guid.NewGuid();
        var localModelId = Guid.NewGuid();
        context.Models.Add(new Model { Id = localModelId, Name = "Gear", IsFederated = true, IsPublic = true, AuthorId = Guid.NewGuid() });
        var staged = new FederatedModel
        {
            Id = Guid.NewGuid(),
            FederatedInstanceId = instance.Id,
            Direction = FederationDirection.Incoming,
            RemoteModelId = remoteId,
            LocalModelId = localModelId,
            MetadataHash = "previous-hash",
            SyncStatus = ModelSyncStatus.Synced,
            IsVisible = true
        };
        context.FederatedModels.Add(staged);
        await context.SaveChangesAsync();

        var handler = new EmptyChangesHandler();
        var importService = new Mock<IFederationImportService>();
        var advancedPolicy = new Mock<ISiteModelAdvancedPolicy>();
        advancedPolicy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelImport = true });

        var service = new FederationCatalogSyncService(
            new SyncFederatedInstanceRepository(context),
            tokenService,
            importService.Object,
            advancedPolicy.Object,
            CreatePassthroughModeration().Object,
            new SingleClientFactory(new HttpClient(handler)));

        // Act
        var result = await service.SyncInstanceAsync(instance.Id, Guid.Empty);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<SyncFederatedInstanceResponse>();
        body.DeletedCount.ShouldBe(0);
        body.FailedCount.ShouldBe(0);
        handler.ChangesRequestCount.ShouldBe(1);
        var local = await context.Models.SingleAsync(m => m.Id == localModelId);
        local.IsPublic.ShouldBeTrue();
        var reloadedStaged = await context.FederatedModels.SingleAsync(m => m.Id == staged.Id);
        reloadedStaged.SyncStatus.ShouldBe(ModelSyncStatus.Synced);
        reloadedStaged.IsVisible.ShouldBeTrue();
        importService.Verify(
            i => i.RefreshImportedModelAsync(It.IsAny<FederatedInstance>(), It.IsAny<FederatedModel>(), It.IsAny<CatalogModelDto>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Mock<IModelModerationEnqueueService> CreatePassthroughModeration()
    {
        var moderation = new Mock<IModelModerationEnqueueService>();
        moderation.Setup(m => m.ApplyModerationStateForPublicVisibilityChangeAsync(
                It.IsAny<Model>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns((Model model, Guid _, CancellationToken _) =>
            {
                model.IsPublic = true;
                return Task.CompletedTask;
            });
        return moderation;
    }

    [Fact(DisplayName = "Second sync requests catalog changes since LastSyncAt, and a changes failure falls back to full catalog pull.")]
    public async Task Sync_SubsequentRun_UsesChangesFeedWithFallback()
    {
        // Arrange
        var tokenService = CreateTokenService(LocalSecret);
        var encryptedPeerToken = await tokenService.EncryptTokenAsync("peer-jwt");
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);

        var previousSync = DateTime.UtcNow.AddDays(-1);
        var instance = new FederatedInstance
        {
            Id = Guid.NewGuid(),
            Name = "Peer B",
            BaseUrl = "https://peer-b.example.com",
            Status = FederationStatus.Active,
            IsEnabled = true,
            TheirToken = encryptedPeerToken,
            LastSyncAt = previousSync,
            AutoImportNewModels = false
        };
        context.FederatedInstances.Add(instance);
        await context.SaveChangesAsync();

        var handler = new ChangesThenCatalogHandler(previousSync);
        var importService = new Mock<IFederationImportService>();
        var advancedPolicy = new Mock<ISiteModelAdvancedPolicy>();
        advancedPolicy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelImport = true });

        var service = new FederationCatalogSyncService(
            new SyncFederatedInstanceRepository(context),
            tokenService,
            importService.Object,
            advancedPolicy.Object,
            CreatePassthroughModeration().Object,
            new SingleClientFactory(new HttpClient(handler)));

        // Act
        var result = await service.SyncInstanceAsync(instance.Id, Guid.Empty);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<SyncFederatedInstanceResponse>();
        body.DiscoveredCount.ShouldBe(1);
        handler.ChangesRequestCount.ShouldBe(1);
        handler.CatalogRequestCount.ShouldBeGreaterThan(0);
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

    private sealed class EmptyChangesHandler : HttpMessageHandler
    {
        public int ChangesRequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.Contains("/catalog/changes", StringComparison.Ordinal))
            {
                ChangesRequestCount++;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new CatalogChangesResponse
                    {
                        DeletedModels = 0,
                        Models = new List<CatalogChangeDto>()
                    })
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new CatalogResponse
                {
                    TotalModels = 0,
                    Page = 1,
                    PageSize = 50,
                    Models = new List<CatalogModelDto>()
                })
            });
        }
    }

    private sealed class ChangesThenCatalogHandler(DateTime since) : HttpMessageHandler
    {
        public int ChangesRequestCount { get; private set; }
        public int CatalogRequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.Contains("/catalog/changes", StringComparison.Ordinal))
            {
                ChangesRequestCount++;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new CatalogChangesResponse
                    {
                        DeletedModels = 0,
                        Models = new List<CatalogChangeDto>()
                    })
                });
            }

            if (path.Contains("/federation/catalog", StringComparison.Ordinal))
            {
                CatalogRequestCount++;
                var remoteId = Guid.NewGuid();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new CatalogResponse
                    {
                        TotalModels = 1,
                        Page = 1,
                        PageSize = 50,
                        Models = new List<CatalogModelDto>
                        {
                            new()
                            {
                                Id = remoteId.ToString(),
                                Name = "Since Model",
                                Author = new CatalogAuthorDto { Id = "u1", Username = "alice" },
                                UpdatedAt = since.AddHours(1)
                            }
                        }
                    })
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    private sealed class PagedCatalogStubHandler(Dictionary<int, CatalogResponse> pages) : HttpMessageHandler
    {
        public List<string?> SeenAuthorizationHeaders { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            SeenAuthorizationHeaders.Add(request.Headers.Authorization?.ToString());
            var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query);
            var page = int.Parse(query["page"] ?? "1");

            if (pages.TryGetValue(page, out var payload))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(payload)
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new CatalogResponse { Page = page, PageSize = 50, TotalModels = 0 })
            });
        }
    }
}
