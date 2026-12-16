using Moq;
using PolyBucket.Api.Features.Files.GetSupportedExtensions.Domain;
using PolyBucket.Api.Features.Files.GetSupportedExtensions.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Files.GetSupportedExtensions.Domain;

public class GetSupportedExtensionsServiceTests
{
    [Fact(DisplayName = "When extensions are requested, the service returns the repository list for the same cancellation token.")]
    public async Task GetSupportedExtensionsAsync_PassesTokenAndReturnsRepositoryList()
    {
        // Arrange
        var seenToken = CancellationToken.None;
        var tokenSource = new CancellationTokenSource();
        var repository = new Mock<IGetSupportedExtensionsRepository>();
        repository
            .Setup(item => item.GetExtensionsAsync(It.IsAny<CancellationToken>()))
            .Callback<CancellationToken>(token => seenToken = token)
            .ReturnsAsync([".obj", ".stl"]);
        var service = new GetSupportedExtensionsService(repository.Object);

        // Act
        var result = await service.GetSupportedExtensionsAsync(tokenSource.Token);

        // Assert
        result.ShouldBe([".obj", ".stl"]);
        seenToken.ShouldBe(tokenSource.Token);
        repository.Verify(item => item.GetExtensionsAsync(tokenSource.Token), Times.Once);
    }
}
