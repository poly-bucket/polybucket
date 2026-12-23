using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.Comments.GetModeratedComments.Domain;
using PolyBucket.Api.Features.Comments.GetModeratedComments.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.GetModeratedComments.Domain;

public class GetModeratedCommentsServiceTests
{
    [Theory(DisplayName = "When paging is out of range, the repository is not called.")]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetAsync_InvalidPage_ReturnsError(int page, int pageSize)
    {
        // Arrange
        var repository = new Mock<IGetModeratedCommentsRepository>();
        var service = new GetModeratedCommentsService(
            repository.Object,
            new Mock<PolyBucket.Api.Features.Comments.GetCommentsForTarget.Domain.ICommentResponseMapper>().Object,
            new Mock<PolyBucket.Api.Features.Comments.Domain.ICommentPermissionEvaluator>().Object);

        // Act
        var result = await service.GetAsync(page, pageSize, null, false, CancellationToken.None);

        // Assert
        result.Comments.ShouldBeNull();
        result.ErrorMessage.ShouldNotBeNull();
        result.ErrorMessage.ShouldContain("Page must be at least 1");
        repository.Verify(r => r.GetModeratedCommentsAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
