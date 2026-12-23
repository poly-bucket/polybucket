using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Comments.GetCommentStatistics.Domain;
using PolyBucket.Api.Features.Comments.GetCommentStatistics.Http;
using PolyBucket.Api.Features.Comments.Plugins;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Comments.GetCommentStatistics;

public class GetCommentStatisticsControllerTests
{
    private readonly Mock<IGetCommentStatisticsService> _service = new();

    [Fact(DisplayName = "When the target is valid, statistics are returned.")]
    public async Task GetStatistics_Valid_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.GetAsync("model", modelId, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetCommentStatisticsResult(new CommentStatistics(), null));
        var controller = new GetCommentStatisticsController(_service.Object).WithUser(Guid.NewGuid());

        // Act
        var result = await controller.GetStatistics("model", modelId, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<OkObjectResult>();
    }

    [Fact(DisplayName = "When the target type is invalid, the controller returns BadRequest.")]
    public async Task GetStatistics_InvalidTarget_ReturnsBadRequest()
    {
        // Arrange
        _service.Setup(s => s.GetAsync("printer", It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetCommentStatisticsResult(null, "Invalid target type: printer"));
        var controller = new GetCommentStatisticsController(_service.Object).WithUser(Guid.NewGuid());

        // Act
        var result = await controller.GetStatistics("printer", Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.ShouldBeOfType<BadRequestObjectResult>();
    }

    [Fact(DisplayName = "When the caller cannot view the target, the controller returns NotFound.")]
    public async Task GetStatistics_InaccessibleTarget_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service.Setup(s => s.GetAsync("model", modelId, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetCommentStatisticsResult(null, null, NotFound: true));
        var controller = new GetCommentStatisticsController(_service.Object).WithUser(Guid.NewGuid());

        // Act
        var result = await controller.GetStatistics("model", modelId, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<NotFoundResult>();
    }
}
