using System.IO.Compression;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.Models.DownloadModel.Domain;
using PolyBucket.Api.Features.Models.DownloadModel.Repository;
using PolyBucket.Api.Features.Models.RecordModelDownload.Domain;
using PolyBucket.Api.Features.Models.UploadValidation.Domain;
using PolyBucket.Database.Entities.Models;
using PolyBucket.Database.Entities.Models.Enums;
using PolyBucket.Storage;
using PolyBucket.Storage.Settings;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Models.DownloadModel.Domain;

public class DownloadModelServiceTests
{
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] StlBytes = Encoding.UTF8.GetBytes("solid polybucket-test\nendsolid polybucket-test\n");

    [Fact(DisplayName = "When a PNG cover is packed with two model files, the zip names it thumbnail.png.")]
    public async Task DownloadAsync_WhenPngCoverAndTwoFiles_PacksPngBytesAsThumbnailPng()
    {
        // Arrange
        var harness = Create(
            [Stl("a.stl"), Stl("b.stl")],
            thumbnailUrl: "covers/thumb.png",
            thumbnailBytes: PngBytes);

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        var zipBytes = await MaterializeZipAsync(outcome);
        ReadEntryFromZip(zipBytes, "thumbnail.png").ShouldBe(PngBytes);
        ZipHasEntryInZip(zipBytes, "thumbnail.jpg").ShouldBeFalse();
    }

    [Fact(DisplayName = "When the storage key says .jpg but the bytes are PNG, the zip names it thumbnail.png.")]
    public async Task DownloadAsync_WhenJpgKeyContainsPngBytes_PacksThumbnailPng()
    {
        // Arrange
        var harness = Create(
            [Stl("a.stl"), Stl("b.stl")],
            thumbnailUrl: "covers/thumb.jpg",
            thumbnailBytes: PngBytes);

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        var zipBytes = await MaterializeZipAsync(outcome);
        ReadEntryFromZip(zipBytes, "thumbnail.png").ShouldBe(PngBytes);
        ZipHasEntryInZip(zipBytes, "thumbnail.jpg").ShouldBeFalse();
    }

    [Fact(DisplayName = "When a JPEG cover is packed with two model files, thumbnail.jpg starts with the JPEG marker.")]
    public async Task DownloadAsync_WhenJpegCoverAndTwoFiles_PacksJpegBytesAsThumbnailJpg()
    {
        // Arrange
        var harness = Create(
            [Stl("a.stl"), Stl("b.stl")],
            thumbnailUrl: "covers/thumb.jpg",
            thumbnailBytes: JpegBytes);

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        var entry = await ReadEntryAsync(outcome, "thumbnail.jpg");
        entry.ShouldBe(JpegBytes);
    }

    [Fact(DisplayName = "When a model has one file and a thumbnail, the download returns that file.")]
    public async Task DownloadAsync_WhenOneFileAndThumbnail_ReturnsSingleFile()
    {
        // Arrange
        var harness = Create(
            [Stl("part.stl")],
            thumbnailUrl: "covers/thumb.png",
            thumbnailBytes: PngBytes);

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        outcome.Kind.ShouldBe(DownloadModelOutcomeKind.OkSingleFile);
        outcome.FileName.ShouldBe("part.stl");
        outcome.FileStream.ShouldNotBeNull();
        using var buffer = new MemoryStream();
        await outcome.FileStream.CopyToAsync(buffer);
        buffer.ToArray().ShouldBe(StlBytes);
    }

    [Fact(DisplayName = "When a completed preview is a PNG, the zip names the entry with a png extension.")]
    public async Task DownloadAsync_WhenPreviewIsPng_PacksPngBytesAsPng()
    {
        // Arrange
        var preview = new DownloadModelPreviewItem
        {
            Id = Guid.NewGuid(),
            Size = "medium",
            StorageKey = "previews/model/medium.png",
            Width = 640,
            Height = 480
        };
        var harness = Create(
            [Stl("part.stl")],
            previews: [preview],
            extraObjects: new Dictionary<string, byte[]> { [preview.StorageKey] = PngBytes });

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        var zipBytes = await MaterializeZipAsync(outcome);
        ReadEntryFromZip(zipBytes, "previews/preview_medium_640x480.png").ShouldBe(PngBytes);
        ZipHasEntryInZip(zipBytes, "previews/preview_medium_640x480.jpg").ShouldBeFalse();
    }

    [Fact(DisplayName = "When a model file is stored gzipped, the zip entry is the decompressed STL text.")]
    public async Task DownloadAsync_WhenModelFileIsGzip_PacksDecompressedBytes()
    {
        // Arrange
        var plain = Encoding.UTF8.GetBytes("solid plain-part\nendsolid plain-part\n");
        var compressed = Encoding.UTF8.GetBytes("solid compressed-part\nendsolid compressed-part\n");
        var harness = Create(
        [
            Stl("plain.stl", plain),
            Stl("part.stl", Gzip(compressed), "models/part.stl.gz")
        ]);

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        var entry = await ReadEntryAsync(outcome, "files/part.stl");
        entry.ShouldBe(compressed);
        entry.Take(2).SequenceEqual(new byte[] { 0x1F, 0x8B }).ShouldBeFalse();
    }

    [Fact(DisplayName = "When a thumbnail object key ends in .gz, the zip stores the decompressed PNG as thumbnail.png.")]
    public async Task DownloadAsync_WhenThumbnailIsGzip_PacksDecompressedPng()
    {
        // Arrange
        var harness = Create(
            [Stl("a.stl"), Stl("b.stl")],
            thumbnailUrl: "covers/thumb.png.gz",
            thumbnailBytes: Gzip(PngBytes));

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        var zipBytes = await MaterializeZipAsync(outcome);
        ReadEntryFromZip(zipBytes, "thumbnail.png").ShouldBe(PngBytes);
        ZipHasEntryInZip(zipBytes, "thumbnail.jpg").ShouldBeFalse();
    }

    [Fact(DisplayName = "When the thumbnail URL is presigned, the zip stores the object bytes as thumbnail.png.")]
    public async Task DownloadAsync_WhenThumbnailUrlIsPresigned_DownloadsObjectKeyAndPacksPng()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var objectKey = $"previews/{modelId}/thumbnail_x.png";
        var harness = Create(
            [Stl("a.stl"), Stl("b.stl")],
            thumbnailUrl: $"http://storage/polybucket-uploads/{objectKey}",
            thumbnailBytes: PngBytes,
            thumbnailStorageKey: objectKey);

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        (await ReadEntryAsync(outcome, "thumbnail.png")).ShouldBe(PngBytes);
        harness.Storage.Verify(
            storage => storage.DownloadAsync(objectKey, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "When a downloaded PNG cover is uploaded, validation succeeds.")]
    public async Task DownloadAsync_WhenPngCoverIsUploaded_ValidationSucceeds()
    {
        // Arrange
        var harness = Create(
            [Stl("a.stl"), Stl("b.stl")],
            thumbnailUrl: "covers/thumb.png",
            thumbnailBytes: PngBytes);
        var limits = new Mock<IModelUploadLimitsProvider>();
        limits
            .Setup(provider => provider.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(ImageAndStlSnapshot());
        var validator = new ModelUploadValidator(limits.Object);

        // Act
        var outcome = await DownloadAsync(harness);
        var files = ToFormFiles(await MaterializeZipAsync(outcome));
        var result = await validator.ValidateAsync(files, CancellationToken.None);

        // Assert
        result.ShouldBeNull();
    }

    private static async Task<DownloadModelOutcome> DownloadAsync(DownloadHarness harness)
    {
        return await harness.Service.DownloadAsync(harness.Bundle.Id, harness.User, CancellationToken.None);
    }

    private static DownloadHarness Create(
        IReadOnlyList<ModelFileSeed> files,
        string? thumbnailUrl = null,
        byte[]? thumbnailBytes = null,
        string? thumbnailStorageKey = null,
        IReadOnlyList<DownloadModelPreviewItem>? previews = null,
        IReadOnlyDictionary<string, byte[]>? extraObjects = null,
        Mock<IModelDownloadZipBuildGate>? zipBuildGate = null)
    {
        var objects = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            objects[file.Path] = file.Bytes;
        }

        if (thumbnailBytes != null)
        {
            var key = thumbnailStorageKey ?? thumbnailUrl;
            key.ShouldNotBeNull();
            objects[key] = thumbnailBytes;
        }

        if (extraObjects != null)
        {
            foreach (var pair in extraObjects)
            {
                objects[pair.Key] = pair.Value;
            }
        }

        var bundle = new DownloadModelBundle
        {
            Id = Guid.NewGuid(),
            Name = "Widget",
            AuthorId = Guid.NewGuid(),
            Privacy = PrivacySettings.Public,
            ThumbnailUrl = thumbnailUrl,
            Files = files.Select(file => new DownloadModelFileItem
            {
                Id = Guid.NewGuid(),
                Name = file.Name,
                Path = file.Path,
                MimeType = "model/stl"
            }).ToList(),
            Previews = previews?.ToList() ?? []
        };

        var repository = new Mock<IDownloadModelRepository>();
        repository
            .Setup(item => item.GetBundleForDownloadAsync(bundle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(bundle);

        var access = new Mock<IModelFileAccessEvaluator>();
        access
            .Setup(item => item.CanDownloadModelAsync(It.IsAny<Model>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelDownloadAccessResult.Allowed);

        var storage = new Mock<IStorageService>();
        storage
            .Setup(item => item.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string key, CancellationToken _) =>
            {
                var copy = objects[key].ToArray();
                return Task.FromResult<Stream>(new MemoryStream(copy));
            });

        var userId = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            "Test"));
        var httpContext = new DefaultHttpContext { User = user };
        var httpContextAccessor = new Mock<IHttpContextAccessor>();
        httpContextAccessor.Setup(item => item.HttpContext).Returns(httpContext);

        var counter = new Mock<IModelDownloadCounter>();
        counter
            .Setup(item => item.TryRecordDownloadAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true));

        var gate = zipBuildGate ?? new Mock<IModelDownloadZipBuildGate>();
        if (zipBuildGate == null)
        {
            gate
                .Setup(item => item.TryAcquireAsync(It.IsAny<CancellationToken>()))
                .Returns(new ValueTask<bool>(true));
        }

        var service = new DownloadModelService(
            repository.Object,
            access.Object,
            storage.Object,
            Options.Create(new StorageSettings { BucketName = "polybucket-uploads" }),
            httpContextAccessor.Object,
            counter.Object,
            gate.Object,
            new ModelDownloadZipWriter(),
            new Mock<ILogger<DownloadModelService>>().Object);

        return new DownloadHarness(service, storage, bundle, user);
    }

    private static ModelFileSeed Stl(string name, byte[]? bytes = null, string? path = null)
    {
        return new ModelFileSeed(name, path ?? $"models/{name}", bytes ?? StlBytes);
    }

    [Fact(DisplayName = "When a model file object is missing from storage, FAILED_FILES.txt lists it in the zip.")]
    public async Task DownloadAsync_WhenModelFileMissing_IncludesFailedFilesManifest()
    {
        // Arrange
        var harness = Create(
        [
            Stl("present.stl"),
            Stl("missing.stl", path: "models/missing.stl")
        ]);
        harness.Storage
            .Setup(storage => storage.DownloadAsync("models/missing.stl", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FileNotFoundException());

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        var zipBytes = await MaterializeZipAsync(outcome);
        ZipHasEntryInZip(zipBytes, "FAILED_FILES.txt").ShouldBeTrue();
        var manifest = Encoding.UTF8.GetString(ReadEntryFromZip(zipBytes, "FAILED_FILES.txt"));
        manifest.ShouldContain("missing.stl");
    }

    [Fact(DisplayName = "When the ZIP build gate cannot be acquired, the service returns ServiceUnavailable.")]
    public async Task DownloadAsync_WhenZipGateUnavailable_ReturnsServiceUnavailable()
    {
        // Arrange
        var gate = new Mock<IModelDownloadZipBuildGate>();
        gate
            .Setup(item => item.TryAcquireAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<bool>(false));
        var harness = Create([Stl("a.stl"), Stl("b.stl")], zipBuildGate: gate);

        // Act
        var outcome = await DownloadAsync(harness);

        // Assert
        outcome.Kind.ShouldBe(DownloadModelOutcomeKind.ServiceUnavailable);
        gate.Verify(item => item.Release(), Times.Never);
    }

    private static async Task<byte[]> MaterializeZipAsync(DownloadModelOutcome outcome)
    {
        outcome.Kind.ShouldBe(DownloadModelOutcomeKind.OkZip);
        outcome.ZipStream.ShouldNotBeNull();
        await using var zipStream = outcome.ZipStream;
        using var buffer = new MemoryStream();
        await zipStream.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    private static async Task<byte[]> ReadEntryAsync(DownloadModelOutcome outcome, string entryName) =>
        ReadEntryFromZip(await MaterializeZipAsync(outcome), entryName);

    private static byte[] ReadEntryFromZip(byte[] zipBytes, string entryName)
    {
        using var stream = new MemoryStream(zipBytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var entry = archive.GetEntry(entryName);
        entry.ShouldNotBeNull();
        using var entryStream = entry.Open();
        using var buffer = new MemoryStream();
        entryStream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static bool ZipHasEntryInZip(byte[] zipBytes, string entryName)
    {
        using var stream = new MemoryStream(zipBytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        return archive.GetEntry(entryName) != null;
    }

    private static IFormFile[] ToFormFiles(byte[] zipBytes)
    {
        using var stream = new MemoryStream(zipBytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        return archive.Entries
            .Where(entry => !string.IsNullOrEmpty(entry.Name))
            .Select(entry =>
            {
                using var entryStream = entry.Open();
                using var buffer = new MemoryStream();
                entryStream.CopyTo(buffer);
                return CreateFormFile(entry.Name, buffer.ToArray());
            })
            .ToArray();
    }

    private static IFormFile CreateFormFile(string name, byte[] bytes)
    {
        var mock = new Mock<IFormFile>();
        mock.Setup(file => file.FileName).Returns(name);
        mock.Setup(file => file.Length).Returns(bytes.Length);
        mock.Setup(file => file.ContentType).Returns("application/octet-stream");
        mock.Setup(file => file.OpenReadStream()).Returns(() => new MemoryStream(bytes));
        return mock.Object;
    }

    private static ModelUploadLimitsSnapshot ImageAndStlSnapshot()
    {
        return new ModelUploadLimitsSnapshot
        {
            SiteMaxFileSizeBytes = 100 * 1024 * 1024,
            MaxFilesPerUpload = 10,
            EnabledFileTypes =
            [
                new ModelUploadFileTypeLimit
                {
                    Extension = ".stl",
                    Category = "3D",
                    MaxFileSizeBytes = 100 * 1024 * 1024
                },
                new ModelUploadFileTypeLimit
                {
                    Extension = ".jpg",
                    Category = "Image",
                    MaxFileSizeBytes = 100 * 1024 * 1024
                },
                new ModelUploadFileTypeLimit
                {
                    Extension = ".png",
                    Category = "Image",
                    MaxFileSizeBytes = 100 * 1024 * 1024
                }
            ],
            ExtensionCategories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [".stl"] = "3D",
                [".jpg"] = "Image",
                [".png"] = "Image"
            }
        };
    }

    private static byte[] Gzip(byte[] payload)
    {
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(payload);
        }

        return compressed.ToArray();
    }

    private sealed record DownloadHarness(
        DownloadModelService Service,
        Mock<IStorageService> Storage,
        DownloadModelBundle Bundle,
        ClaimsPrincipal User);

    private sealed record ModelFileSeed(string Name, string Path, byte[] Bytes);
}
