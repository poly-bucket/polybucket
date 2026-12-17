using PolyBucket.Api.Common.Services;
using Shouldly;

namespace PolyBucket.Api.Tests.Common.Services;

public class FileSignatureValidatorTests
{
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF];

    [Fact(DisplayName = "When PNG bytes are stored under a jpg key, the archive extension is png.")]
    public void ResolveArchiveExtension_WhenJpgKeyContainsPngBytes_ReturnsPng()
    {
        // Arrange
        const string storagePath = "covers/thumb.jpg";

        // Act
        var extension = FileSignatureValidator.ResolveArchiveExtension(storagePath, PngBytes);

        // Assert
        extension.ShouldBe(".png");
    }

    [Fact(DisplayName = "When JPEG bytes are stored under a jpeg key, the archive extension stays jpeg.")]
    public void ResolveArchiveExtension_WhenJpegKeyContainsJpegBytes_ReturnsJpeg()
    {
        // Arrange
        const string storagePath = "covers/thumb.jpeg";

        // Act
        var extension = FileSignatureValidator.ResolveArchiveExtension(storagePath, JpegBytes);

        // Assert
        extension.ShouldBe(".jpeg");
    }

    [Fact(DisplayName = "When a gzip storage key wraps PNG bytes, the archive extension is png.")]
    public void ResolveArchiveExtension_WhenGzipKeyContainsPngBytes_ReturnsPng()
    {
        // Arrange
        const string storagePath = "covers/thumb.png.gz";

        // Act
        var extension = FileSignatureValidator.ResolveArchiveExtension(storagePath, PngBytes);

        // Assert
        extension.ShouldBe(".png");
    }

    [Fact(DisplayName = "When the bytes have no image signature, the archive extension comes from the storage key.")]
    public void ResolveArchiveExtension_WhenBytesAreUnknown_ReturnsKeyExtension()
    {
        // Arrange
        const string storagePath = "covers/scan.tiff";
        var bytes = "not-an-image"u8.ToArray();

        // Act
        var extension = FileSignatureValidator.ResolveArchiveExtension(storagePath, bytes);

        // Assert
        extension.ShouldBe(".tiff");
    }
}
