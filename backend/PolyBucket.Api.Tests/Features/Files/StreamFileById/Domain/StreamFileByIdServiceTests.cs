using System.Security.Claims;
using Moq;
using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.Files.StreamFileById.Domain;
using PolyBucket.Api.Features.Files.StreamFileById.Repository;
using PolyBucket.Database.Entities.Models;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.StreamFileById.Domain;

public class StreamFileByIdServiceTests
{
    private readonly Mock<IStreamFileByIdRepository> _repository = new();
    private readonly Mock<IModelFileAccessEvaluator> _access = new();
    private readonly StreamFileByIdService _service;

    public StreamFileByIdServiceTests()
    {
        _service = new StreamFileByIdService(_repository.Object, _access.Object);
    }

    [Fact(DisplayName = "When the file is missing, StreamAsync returns NotFound and does not download.")]
    public async Task StreamAsync_WhenFileIsMissing_ReturnsNotFound()
    {
        // Arrange
        _repository
            .Setup(repository => repository.GetFileWithModelAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ModelFile?)null);

        // Act
        var result = await _service.StreamAsync(Guid.NewGuid(), new ClaimsPrincipal(), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamFileByIdStatus.NotFound);
        _repository.Verify(repository => repository.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When the file has no model, StreamAsync returns NotFound and does not download.")]
    public async Task StreamAsync_WhenModelIsNull_ReturnsNotFound()
    {
        // Arrange
        var file = new ModelFile { Id = Guid.NewGuid(), Name = "a.stl", Path = "a.stl", Model = null! };
        _repository
            .Setup(repository => repository.GetFileWithModelAsync(file.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(file);

        // Act
        var result = await _service.StreamAsync(file.Id, new ClaimsPrincipal(), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamFileByIdStatus.NotFound);
        _repository.Verify(repository => repository.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "When download access is denied, StreamAsync maps the status and does not download.")]
    [InlineData(ModelDownloadAccessResult.Disabled, StreamFileByIdStatus.Disabled)]
    [InlineData(ModelDownloadAccessResult.SignInRequired, StreamFileByIdStatus.Unauthorized)]
    [InlineData(ModelDownloadAccessResult.Forbidden, StreamFileByIdStatus.Forbidden)]
    public async Task StreamAsync_WhenAccessIsDenied_MapsStatus(ModelDownloadAccessResult access, StreamFileByIdStatus expected)
    {
        // Arrange
        var file = FileWithModel("objects/a.stl", "model/stl");
        _repository
            .Setup(repository => repository.GetFileWithModelAsync(file.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(file);
        _access
            .Setup(evaluator => evaluator.CanDownloadModelAsync(file.Model, It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(access);

        // Act
        var result = await _service.StreamAsync(file.Id, new ClaimsPrincipal(), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(expected);
        _repository.Verify(repository => repository.DownloadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "When storage returns no stream, StreamAsync returns StorageMissing.")]
    public async Task StreamAsync_WhenStorageStreamIsNull_ReturnsStorageMissing()
    {
        // Arrange
        var file = FileWithModel("objects/a.stl", "model/stl");
        Allow(file);
        _repository
            .Setup(repository => repository.DownloadAsync(file.Path, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Stream?)null);

        // Act
        var result = await _service.StreamAsync(file.Id, new ClaimsPrincipal(), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamFileByIdStatus.StorageMissing);
    }

    [Fact(DisplayName = "When access is allowed, StreamAsync returns the file name, stream, and MIME type.")]
    public async Task StreamAsync_WhenAllowed_ReturnsFile()
    {
        // Arrange
        var file = FileWithModel("objects/a.stl", "model/stl");
        var stream = new MemoryStream([1, 2, 3]);
        Allow(file);
        _repository
            .Setup(repository => repository.DownloadAsync("objects/a.stl", It.IsAny<CancellationToken>()))
            .ReturnsAsync(stream);

        // Act
        var result = await _service.StreamAsync(file.Id, new ClaimsPrincipal(), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamFileByIdStatus.Success);
        result.Content.ShouldBeSameAs(stream);
        result.FileName.ShouldBe("widget.stl");
        result.MimeType.ShouldBe("model/stl");
        _repository.Verify(repository => repository.DownloadAsync("objects/a.stl", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "When the file MIME type is null, StreamAsync uses application/octet-stream.")]
    public async Task StreamAsync_WhenMimeTypeIsNull_UsesOctetStream()
    {
        // Arrange
        var file = FileWithModel("objects/a.stl", null);
        Allow(file);
        _repository
            .Setup(repository => repository.DownloadAsync(file.Path, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream([1]));

        // Act
        var result = await _service.StreamAsync(file.Id, new ClaimsPrincipal(), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(StreamFileByIdStatus.Success);
        result.MimeType.ShouldBe("application/octet-stream");
    }

    private void Allow(ModelFile file)
    {
        _repository
            .Setup(repository => repository.GetFileWithModelAsync(file.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(file);
        _access
            .Setup(evaluator => evaluator.CanDownloadModelAsync(file.Model, It.IsAny<ClaimsPrincipal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ModelDownloadAccessResult.Allowed);
    }

    private static ModelFile FileWithModel(string path, string? mimeType)
    {
        var model = new Model { Id = Guid.NewGuid(), Name = "Widget" };
        return new ModelFile
        {
            Id = Guid.NewGuid(),
            Name = "widget.stl",
            Path = path,
            MimeType = mimeType!,
            Model = model,
            ModelId = model.Id
        };
    }
}
