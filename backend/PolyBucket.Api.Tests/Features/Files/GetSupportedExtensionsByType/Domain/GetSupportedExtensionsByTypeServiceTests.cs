using Moq;
using PolyBucket.Api.Features.Files.GetSupportedExtensionsByType.Domain;
using PolyBucket.Api.Features.Files.GetSupportedExtensionsByType.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetSupportedExtensionsByType.Domain;

public class GetSupportedExtensionsByTypeServiceTests
{
    [Fact(DisplayName = "When extensions are requested for a type, the service passes that type and cancellation token to the repository.")]
    public async Task GetSupportedExtensionsForTypeAsync_PassesTypeAndToken()
    {
        // Arrange
        string? seenType = null;
        var seenToken = CancellationToken.None;
        var tokenSource = new CancellationTokenSource();
        var repository = new Mock<IGetSupportedExtensionsByTypeRepository>();
        repository
            .Setup(item => item.GetExtensionsForTypeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((fileType, token) =>
            {
                seenType = fileType;
                seenToken = token;
            })
            .ReturnsAsync([".png"]);
        var service = new GetSupportedExtensionsByTypeService(repository.Object);

        // Act
        var result = await service.GetSupportedExtensionsForTypeAsync("Image", tokenSource.Token);

        // Assert
        result.ShouldBe([".png"]);
        seenType.ShouldBe("Image");
        seenToken.ShouldBe(tokenSource.Token);
    }
}
