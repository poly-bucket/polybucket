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
using PolyBucket.Api.Features.SystemSettings.Services;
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

    private static FederationImportService CreateImportService(
        PolyBucketDbContext context,
        IFederationTokenService tokenService,
        IStorageService storageService,
        HttpMessageHandler handler)
    {
        var federationRepo = new Mock<IFederationRepository>();
        var httpContextAccessor = new Mock<IHttpContextAccessor>();
        httpContextAccessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);

        var featurePolicy = new Mock<ISiteModelFeaturePolicy>();
        featurePolicy.Setup(p => p.ValidateModelCreationQuotaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelCreationQuotaOutcome.Allowed);

        var advancedPolicy = new Mock<ISiteModelAdvancedPolicy>();
        advancedPolicy.Setup(p => p.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(SiteModelAdvancedPolicySnapshot.FailClosed with { EnableModelImport = true });

        var compressionPolicy = new Mock<ISiteUploadCompressionPolicy>();
        compressionPolicy.Setup(p => p.ShouldCompressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        return new FederationImportService(
            federationRepo.Object,
            context,
            httpContextAccessor.Object,
            new SingleClientFactory(new HttpClient(handler)),
            tokenService,
            storageService,
            featurePolicy.Object,
            advancedPolicy.Object,
            compressionPolicy.Object);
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
