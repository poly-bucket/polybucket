using System;
using System.IO;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Repository;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelThumbnail;

public class GetModelThumbnailServiceTests
{
    private readonly Mock<IGetModelThumbnailRepository> _repository = new();
    private readonly Mock<IStorageService> _storage = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly GetModelThumbnailService _service;

    public GetModelThumbnailServiceTests()
    {
        _service = new GetModelThumbnailService(_repository.Object, _storage.Object, _permissions.Object);
    }

    [Fact(DisplayName = "When a public cover is requested, the service returns the image stream.")]
    public async Task GetAsync_PublicCover_ReturnsImage()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var content = new MemoryStream([9]);
        _repository
            .Setup(r => r.GetAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelThumbnailRecord(modelId, Guid.NewGuid(), PrivacySettings.Public, "models/a/cover.png", []));
        _storage
            .Setup(s => s.DownloadAsync("models/a/cover.png", It.IsAny<CancellationToken>()))
            .ReturnsAsync(content);

        // Act
        var result = await _service.GetAsync(modelId, "cover.png", new ClaimsPrincipal(), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(GetModelThumbnailStatus.Ok);
        result.Content.ShouldBeSameAs(content);
        result.ContentType.ShouldBe("image/png");
        result.Privacy.ShouldBe(PrivacySettings.Public);
    }

    [Fact(DisplayName = "When a stranger requests a private cover, the service forbids the request.")]
    public async Task GetAsync_PrivateCoverForStranger_ReturnsForbidden()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository
            .Setup(r => r.GetAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelThumbnailRecord(modelId, Guid.NewGuid(), PrivacySettings.Private, "models/a/cover.png", []));
        _permissions.Setup(p => p.IsAdminAsync(It.IsAny<Guid>())).ReturnsAsync(false);
        _permissions.Setup(p => p.GetUserRoleAsync(It.IsAny<Guid>())).ReturnsAsync((Role?)null);

        // Act
        var result = await _service.GetAsync(modelId, "cover.png", Stranger(), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(GetModelThumbnailStatus.Forbidden);
    }

    [Fact(DisplayName = "When the file name is not a current cover, the service returns not found.")]
    public async Task GetAsync_UnknownFile_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _repository
            .Setup(r => r.GetAsync(modelId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ModelThumbnailRecord(modelId, Guid.NewGuid(), PrivacySettings.Public, "models/a/cover.png", []));

        // Act
        var result = await _service.GetAsync(modelId, "part.stl", new ClaimsPrincipal(), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(GetModelThumbnailStatus.NotFound);
    }

    private static ClaimsPrincipal Stranger()
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
            "Test");
        return new ClaimsPrincipal(identity);
    }
}
