using PolyBucket.Api.Features.Files.Domain;
using PolyBucket.Api.Features.Files.StreamFileById.Domain;
using PolyBucket.Api.Features.Files.StreamModelFile.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.Domain;

public class ModelDownloadAccessMapperTests
{
    [Fact(DisplayName = "When access is Allowed, both stream mappers throw InvalidOperationException.")]
    public void ToStatus_WhenAllowed_Throws()
    {
        // Arrange
        // Act
        var modelFile = () =>
        {
            ModelDownloadAccessMapper.ToStreamModelFileStatus(ModelDownloadAccessResult.Allowed);
        };
        var fileById = () =>
        {
            ModelDownloadAccessMapper.ToStreamFileByIdStatus(ModelDownloadAccessResult.Allowed);
        };

        // Assert
        Should.Throw<InvalidOperationException>(modelFile);
        Should.Throw<InvalidOperationException>(fileById);
    }

    [Theory(DisplayName = "When access is denied, the model-file mapper returns the matching stream status.")]
    [InlineData(ModelDownloadAccessResult.Disabled, StreamModelFileStatus.Disabled)]
    [InlineData(ModelDownloadAccessResult.SignInRequired, StreamModelFileStatus.Unauthorized)]
    [InlineData(ModelDownloadAccessResult.Forbidden, StreamModelFileStatus.Forbidden)]
    public void ToStreamModelFileStatus_MapsDeniedResults(ModelDownloadAccessResult access, StreamModelFileStatus expected)
    {
        // Arrange
        // Act
        var status = ModelDownloadAccessMapper.ToStreamModelFileStatus(access);

        // Assert
        status.ShouldBe(expected);
    }

    [Theory(DisplayName = "When access is denied, the file-by-id mapper returns the matching stream status.")]
    [InlineData(ModelDownloadAccessResult.Disabled, StreamFileByIdStatus.Disabled)]
    [InlineData(ModelDownloadAccessResult.SignInRequired, StreamFileByIdStatus.Unauthorized)]
    [InlineData(ModelDownloadAccessResult.Forbidden, StreamFileByIdStatus.Forbidden)]
    public void ToStreamFileByIdStatus_MapsDeniedResults(ModelDownloadAccessResult access, StreamFileByIdStatus expected)
    {
        // Arrange
        // Act
        var status = ModelDownloadAccessMapper.ToStreamFileByIdStatus(access);

        // Assert
        status.ShouldBe(expected);
    }
}
