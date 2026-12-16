using Moq;
using PolyBucket.Api.Features.Categories.GetCategoryById.Domain;
using PolyBucket.Api.Features.Categories.GetCategoryById.Http;
using PolyBucket.Api.Features.Categories.GetCategoryById.Repository;
using Shouldly;

namespace PolyBucket.Api.Tests.Features.Categories.GetCategoryById.Domain;

public class GetCategoryByIdServiceTests
{
    [Fact(DisplayName = "When the repository returns a category, GetCategoryById returns that category.")]
    public async Task GetCategoryById_Found_ReturnsDto()
    {
        // Arrange
        var id = Guid.NewGuid();
        var dto = new GetCategoryByIdResponseDto { Id = id, Name = "Tools", Description = "Hand tools" };
        var repository = new Mock<IGetCategoryByIdRepository>();
        repository.Setup(r => r.GetCategoryByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(dto);
        var service = new GetCategoryByIdService(repository.Object);

        // Act
        var result = await service.GetCategoryByIdAsync(id, CancellationToken.None);

        // Assert
        result.ShouldBe(dto);
    }

    [Fact(DisplayName = "When the repository returns null, GetCategoryById returns null.")]
    public async Task GetCategoryById_Missing_ReturnsNull()
    {
        // Arrange
        var repository = new Mock<IGetCategoryByIdRepository>();
        repository.Setup(r => r.GetCategoryByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetCategoryByIdResponseDto?)null);
        var service = new GetCategoryByIdService(repository.Object);

        // Act
        var result = await service.GetCategoryByIdAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeNull();
    }
}
