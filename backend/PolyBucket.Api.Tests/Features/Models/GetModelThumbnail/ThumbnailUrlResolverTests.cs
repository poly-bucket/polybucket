using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Models.GetModelThumbnail.Domain;
using PolyBucket.Database.Entities.Models.Enums;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Models.GetModelThumbnail;

public class ThumbnailUrlResolverTests
{
    private readonly Mock<IStorageService> _storage = new();
    private readonly ThumbnailUrlResolver _resolver;

    public ThumbnailUrlResolverTests()
    {
        var calls = 0;
        _storage
            .Setup(s => s.GetPresignedUrlAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                calls++;
                return $"https://storage.example/private.png?sig={calls}";
            });
        _resolver = new ThumbnailUrlResolver(_storage.Object);
    }

    [Fact(DisplayName = "When a private cover is resolved twice, both calls return the same signed URL.")]
    public async Task ResolveAsync_PrivateKey_ReusesSignedUrl()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _storage
            .Setup(s => s.GetPresignedUrlAsync("models/a/cover.png", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://storage.example/private.png?sig=1");

        // Act
        var first = await _resolver.ResolveAsync(modelId, PrivacySettings.Private, "models/a/cover.png", CancellationToken.None);
        var second = await _resolver.ResolveAsync(modelId, PrivacySettings.Private, "models/a/cover.png", CancellationToken.None);

        // Assert
        second.ShouldBe(first);
        second.ShouldBe("https://storage.example/private.png?sig=1");
        _storage.Verify(
            s => s.GetPresignedUrlAsync("models/a/cover.png", It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact(DisplayName = "When a public cover is an object key, the resolver returns the stable thumbnail path.")]
    public async Task ResolveAsync_PublicKey_ReturnsStablePath()
    {
        // Arrange
        var modelId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

        // Act
        var url = await _resolver.ResolveAsync(modelId, PrivacySettings.Public, "models/a/cover.png", CancellationToken.None);

        // Assert
        url.ShouldBe($"/api/models/{modelId}/thumbnail/cover.png");
    }

    [Fact(DisplayName = "When a cover is already an absolute URL, the resolver leaves it unchanged.")]
    public async Task ResolveAsync_AbsoluteUrl_IsUnchanged()
    {
        // Arrange
        var absolute = "https://cdn.example/cover.png";

        // Act
        var url = await _resolver.ResolveAsync(Guid.NewGuid(), PrivacySettings.Public, absolute, CancellationToken.None);

        // Assert
        url.ShouldBe(absolute);
    }
}
