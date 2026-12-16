using System.IO.Compression;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.Files.StreamModelFile.Domain;
using PolyBucket.Api.Features.Files.StreamModelFile.Repository;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.StreamModelFile.Domain;

public class StreamModelFileServiceTests
{
    [Fact(DisplayName = "When the model is missing, StreamAsync returns ModelNotFound.")]
    public async Task StreamAsync_WhenModelIsMissing_ReturnsModelNotFound()
    {
        // Arrange
        var (service, repository, access, _) = Create(null);

        // Act
        var result = await service.StreamAsync(Guid.NewGuid(), "part.stl", false, Context(), Principal(null), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamModelFileStatus.ModelNotFound);
        access.Verify(
            evaluator => evaluator.CanDownloadModelAsync(It.IsAny<Model>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()),
            Times.Never);
        repository.Verify(item => item.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When download access is denied, StreamAsync does not read file bytes.")]
    public async Task StreamAsync_WhenAccessIsDenied_DoesNotDownload()
    {
        // Arrange
        var model = ModelWithFile("files/part.stl", "objects/part.stl");
        var (service, repository, _, _) = Create(model, ModelDownloadAccessResult.Forbidden);

        // Act
        var result = await service.StreamAsync(model.Id, "part.stl", true, Context(), Principal(null), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamModelFileStatus.Forbidden);
        repository.Verify(item => item.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(item => item.TryRecordDownloadAsync(
            It.IsAny<Guid>(),
            It.IsAny<string>(),
            It.IsAny<DateTime>(),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "When the requested name matches exactly, by leaf, by case, or by encoding, StreamAsync returns the file.")]
    [InlineData("files/part.stl")]
    [InlineData("part.stl")]
    [InlineData("PART.STL")]
    [InlineData("files%2Fpart.stl")]
    public async Task StreamAsync_WhenNameMatches_ReturnsSuccess(string requestedName)
    {
        // Arrange
        var model = ModelWithFile("files/part.stl", "objects/part.stl");
        var stream = new MemoryStream([1, 2, 3]);
        var (service, repository, _, _) = Create(model);
        repository
            .Setup(item => item.DownloadAsync("objects/part.stl", It.IsAny<CancellationToken>()))
            .ReturnsAsync(stream);

        // Act
        var result = await service.StreamAsync(model.Id, requestedName, false, Context(), Principal(null), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamModelFileStatus.Success);
        result.FileName.ShouldBe("files/part.stl");
        result.Content.ShouldBeSameAs(stream);
        result.MimeType.ShouldBe("model/stl");
    }

    [Fact(DisplayName = "When the file name does not match, StreamAsync returns FileNotFound and the available names.")]
    public async Task StreamAsync_WhenNameDoesNotMatch_ReturnsAvailableNames()
    {
        // Arrange
        var model = ModelWithFile("a.stl", "objects/a.stl");
        model.Files.Add(new ModelFile { Name = "b.stl", Path = "objects/b.stl" });
        var (service, repository, _, _) = Create(model);

        // Act
        var result = await service.StreamAsync(model.Id, "c.stl", false, Context(), Principal(null), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamModelFileStatus.FileNotFound);
        result.AvailableFilesMessage.ShouldBe("a.stl, b.stl");
        repository.Verify(item => item.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the object key is empty, StreamAsync returns InvalidPath and does not download.")]
    public async Task StreamAsync_WhenObjectKeyIsEmpty_ReturnsInvalidPath()
    {
        // Arrange
        var model = ModelWithFile("part.stl", "http://example/missing");
        var (service, repository, _, _) = Create(model);
        repository.Setup(item => item.ResolveObjectKey(It.IsAny<string>())).Returns(string.Empty);

        // Act
        var result = await service.StreamAsync(model.Id, "part.stl", false, Context(), Principal(null), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamModelFileStatus.InvalidPath);
        repository.Verify(item => item.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When storage returns no stream, StreamAsync returns StorageMissing.")]
    public async Task StreamAsync_WhenStorageStreamIsNull_ReturnsStorageMissing()
    {
        // Arrange
        var model = ModelWithFile("part.stl", "objects/part.stl");
        var (service, repository, _, _) = Create(model);
        repository
            .Setup(item => item.DownloadAsync("objects/part.stl", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Stream?)null);

        // Act
        var result = await service.StreamAsync(model.Id, "part.stl", false, Context(), Principal(null), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamModelFileStatus.StorageMissing);
    }

    [Fact(DisplayName = "When the object key ends in .gz, StreamAsync returns the decompressed bytes.")]
    public async Task StreamAsync_WhenObjectIsGzip_ReturnsDecompressedBytes()
    {
        // Arrange
        var payload = "hello-model"u8.ToArray();
        var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            gzip.Write(payload);
        }

        compressed.Position = 0;
        var model = ModelWithFile("part.stl", "objects/part.stl.gz");
        var (service, repository, _, _) = Create(model);
        repository
            .Setup(item => item.DownloadAsync("objects/part.stl.gz", It.IsAny<CancellationToken>()))
            .ReturnsAsync(compressed);

        // Act
        var result = await service.StreamAsync(model.Id, "part.stl", false, Context(), Principal(null), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamModelFileStatus.Success);
        using var reader = new MemoryStream();
        await result.Content!.CopyToAsync(reader);
        reader.ToArray().ShouldBe(payload);
    }

    [Fact(DisplayName = "When recordDownload is false, StreamAsync does not record a download.")]
    public async Task StreamAsync_WhenRecordDownloadIsFalse_DoesNotRecord()
    {
        // Arrange
        var model = ModelWithFile("part.stl", "objects/part.stl");
        var (service, repository, _, _) = Create(model);
        repository
            .Setup(item => item.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream([1]));

        // Act
        var result = await service.StreamAsync(model.Id, "part.stl", false, Context(), Principal(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamModelFileStatus.Success);
        result.DownloadCounted.ShouldBeFalse();
        repository.Verify(item => item.TryRecordDownloadAsync(
            It.IsAny<Guid>(),
            It.IsAny<string>(),
            It.IsAny<DateTime>(),
            It.IsAny<DateTime>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When recordDownload is true, StreamAsync records with the user viewer key and a 24 hour window.")]
    public async Task StreamAsync_WhenRecordDownloadIsTrue_UsesUserKeyAndDedupWindow()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var model = ModelWithFile("part.stl", "objects/part.stl");
        var (service, repository, _, clock) = Create(model);
        repository
            .Setup(item => item.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream([1]));
        repository
            .Setup(item => item.TryRecordDownloadAsync(
                model.Id,
                $"u:{userId}",
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((9, true));
        var now = clock.GetUtcNow().UtcDateTime;

        // Act
        var result = await service.StreamAsync(model.Id, "part.stl", true, Context(), Principal(userId), CancellationToken.None);

        // Assert
        result.Downloads.ShouldBe(9);
        result.DownloadCounted.ShouldBeTrue();
        repository.Verify(item => item.TryRecordDownloadAsync(
            model.Id,
            $"u:{userId}",
            now,
            now - TimeSpan.FromHours(24),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the caller is anonymous, the viewer key starts with a: and changes with the client address.")]
    public async Task StreamAsync_WhenAnonymous_ViewerKeyChangesWithAddress()
    {
        // Arrange
        var model = ModelWithFile("part.stl", "objects/part.stl");
        var (service, repository, _, _) = Create(model);
        repository
            .Setup(item => item.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream([1]));
        repository
            .Setup(item => item.TryRecordDownloadAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true));
        var anonymous = Principal(null);
        var first = Context("10.0.0.1", "agent");
        var second = Context("10.0.0.2", "agent");
        var third = Context("10.0.0.1", "other-agent");

        // Act
        await service.StreamAsync(model.Id, "part.stl", true, first, anonymous, CancellationToken.None);
        await service.StreamAsync(model.Id, "part.stl", true, second, anonymous, CancellationToken.None);
        await service.StreamAsync(model.Id, "part.stl", true, third, anonymous, CancellationToken.None);

        // Assert
        var firstKey = StreamModelFileViewerKey.Build(first, anonymous);
        var secondKey = StreamModelFileViewerKey.Build(second, anonymous);
        var thirdKey = StreamModelFileViewerKey.Build(third, anonymous);
        firstKey.ShouldStartWith("a:");
        secondKey.ShouldStartWith("a:");
        thirdKey.ShouldStartWith("a:");
        secondKey.ShouldNotBe(firstKey);
        thirdKey.ShouldNotBe(firstKey);
        repository.Verify(item => item.TryRecordDownloadAsync(model.Id, firstKey, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(item => item.TryRecordDownloadAsync(model.Id, secondKey, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(item => item.TryRecordDownloadAsync(model.Id, thirdKey, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static (StreamModelFileService Service, Mock<IStreamModelFileRepository> Repository, Mock<IModelFileAccessEvaluator> Access, FixedTimeProvider Clock) Create(
        Model? model,
        ModelDownloadAccessResult access = ModelDownloadAccessResult.Allowed)
    {
        var repository = new Mock<IStreamModelFileRepository>();
        repository
            .Setup(item => item.GetModelWithFilesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);
        repository
            .Setup(item => item.ResolveObjectKey(It.IsAny<string>()))
            .Returns((string path) => path);
        var evaluator = new Mock<IModelFileAccessEvaluator>();
        if (model != null)
        {
            evaluator
                .Setup(item => item.CanDownloadModelAsync(model, It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(access);
        }

        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));
        var service = new StreamModelFileService(repository.Object, evaluator.Object, clock);
        return (service, repository, evaluator, clock);
    }

    private static Model ModelWithFile(string name, string path)
    {
        var model = new Model
        {
            Id = Guid.NewGuid(),
            Name = "Widget",
            Files = new List<ModelFile>()
        };
        model.Files.Add(new ModelFile
        {
            Id = Guid.NewGuid(),
            ModelId = model.Id,
            Name = name,
            Path = path,
            MimeType = "model/stl"
        });
        return model;
    }

    private static DefaultHttpContext Context(string? ip = null, string? userAgent = null)
    {
        var context = new DefaultHttpContext();
        if (ip != null)
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        }

        if (userAgent != null)
        {
            context.Request.Headers.UserAgent = userAgent;
        }

        return context;
    }

    private static ClaimsPrincipal Principal(Guid? userId)
    {
        if (userId == null)
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }

        return new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString())],
            "Test"));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
