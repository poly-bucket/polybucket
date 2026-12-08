using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using PolyBucket.Api.Features.Federation.GetCatalogModelFile.Domain;
using PolyBucket.Api.Features.Federation.GetCatalogModelFile.Repository;
using PolyBucket.Api.Features.Federation.Services;
using PolyBucket.Database.Entities.Federation;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Persistence;
using PolyBucket.Storage;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.GetCatalogModelFile;

public class GetCatalogModelFileServiceTests
{
    [Fact(DisplayName = "GetFile returns 401 when peer JWT is invalid.")]
    public async Task GetFile_InvalidToken_ReturnsUnauthorized()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);
        var repository = new GetCatalogModelFileRepository(context);
        var validator = new Mock<IFederationPeerTokenValidator>();
        validator.Setup(v => v.ValidateAuthorizationHeaderAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((FederatedInstance?)null);
        var storage = new Mock<IStorageService>();

        var service = new GetCatalogModelFileService(repository, validator.Object, storage.Object);

        // Act
        var result = await service.GetFileAsync(Guid.NewGuid(), Guid.NewGuid(), "Bearer bad");

        // Assert
        result.ShouldBeOfType<UnauthorizedObjectResult>();
    }

    [Fact(DisplayName = "GetFile streams and decompresses a stored .gz file for a public local model.")]
    public async Task GetFile_CompressedPublicLocalModel_StreamsDecompressedBytes()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);

        var modelId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var storedPath = $"models/{modelId}/part.stl.gz";
        var model = new Model
        {
            Id = modelId,
            Name = "Part",
            IsPublic = true,
            IsFederated = false
        };
        var modelFile = new ModelFile
        {
            Id = fileId,
            ModelId = modelId,
            Model = model,
            Name = "part.stl",
            Path = storedPath,
            Size = 100,
            MimeType = "model/stl"
        };
        context.Models.Add(model);
        context.ModelFiles.Add(modelFile);
        await context.SaveChangesAsync();

        var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            var raw = Encoding.UTF8.GetBytes("solid part\nendsolid part");
            gzip.Write(raw, 0, raw.Length);
        }
        compressed.Position = 0;

        var validator = new Mock<IFederationPeerTokenValidator>();
        validator.Setup(v => v.ValidateAuthorizationHeaderAsync("Bearer ok", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederatedInstance { Id = Guid.NewGuid(), Status = FederationStatus.Active, IsEnabled = true });

        var storage = new Mock<IStorageService>();
        storage.Setup(s => s.DownloadAsync(storedPath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(compressed);

        var service = new GetCatalogModelFileService(new GetCatalogModelFileRepository(context), validator.Object, storage.Object);

        // Act
        var result = await service.GetFileAsync(modelId, fileId, "Bearer ok");

        // Assert
        var fileResult = result.ShouldBeOfType<FileStreamResult>();
        fileResult.ContentType.ShouldBe("model/stl");
        fileResult.FileDownloadName.ShouldBe("part.stl");
        using var reader = new StreamReader(fileResult.FileStream, Encoding.UTF8);
        var content = await reader.ReadToEndAsync();
        content.ShouldBe("solid part\nendsolid part");
    }

    [Fact(DisplayName = "GetFile returns 404 for private or federated models.")]
    public async Task GetFile_PrivateOrFederatedModel_ReturnsNotFound()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new PolyBucketDbContext(options);

        var privateModelId = Guid.NewGuid();
        var privateFileId = Guid.NewGuid();
        var privateModel = new Model { Id = privateModelId, Name = "Private", IsPublic = false, IsFederated = false };
        var privateFile = new ModelFile { Id = privateFileId, ModelId = privateModelId, Model = privateModel, Name = "a.stl", Path = "a.stl" };

        var fedModelId = Guid.NewGuid();
        var fedFileId = Guid.NewGuid();
        var fedModel = new Model { Id = fedModelId, Name = "Fed", IsPublic = true, IsFederated = true };
        var fedFile = new ModelFile { Id = fedFileId, ModelId = fedModelId, Model = fedModel, Name = "b.stl", Path = "b.stl" };

        context.Models.AddRange(privateModel, fedModel);
        context.ModelFiles.AddRange(privateFile, fedFile);
        await context.SaveChangesAsync();

        var validator = new Mock<IFederationPeerTokenValidator>();
        validator.Setup(v => v.ValidateAuthorizationHeaderAsync("Bearer ok", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FederatedInstance { Id = Guid.NewGuid(), Status = FederationStatus.Active, IsEnabled = true });

        var storage = new Mock<IStorageService>();
        var service = new GetCatalogModelFileService(new GetCatalogModelFileRepository(context), validator.Object, storage.Object);

        // Act
        var privateResult = await service.GetFileAsync(privateModelId, privateFileId, "Bearer ok");
        var fedResult = await service.GetFileAsync(fedModelId, fedFileId, "Bearer ok");

        // Assert
        privateResult.ShouldBeOfType<NotFoundObjectResult>();
        fedResult.ShouldBeOfType<NotFoundObjectResult>();
    }
}
