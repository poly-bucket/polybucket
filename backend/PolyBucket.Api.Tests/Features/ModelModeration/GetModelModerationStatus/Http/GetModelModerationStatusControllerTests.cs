using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Domain;
using PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetModelModerationStatus.Http;

public class GetModelModerationStatusControllerTests
{
    private readonly Mock<IGetModelModerationStatusService> _service = new();
    private readonly Guid _callerId = Guid.NewGuid();

    [Fact(DisplayName = "An allowed caller receives the review status.")]
    public async Task GetModelModerationStatus_AllowedCaller_ReturnsOk()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        var reviewedAt = new DateTime(2026, 12, 2, 18, 0, 0, DateTimeKind.Utc);
        _service
            .Setup(s => s.GetAsync(modelId, _callerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetModelModerationStatusResult
            {
                Access = GetModelModerationStatusAccess.Success,
                Status = ModelModerationStatus.Approved,
                ReviewedAt = reviewedAt,
                ReviewedByUsername = "moderator"
            });
        var controller = new GetModelModerationStatusController(_service.Object).WithUser(_callerId);

        // Act
        var result = await controller.GetModelModerationStatus(modelId, CancellationToken.None);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        var body = ok.Value.ShouldBeOfType<GetModelModerationStatusResponseDto>();
        body.Status.ShouldBe(ModelModerationStatus.Approved);
        body.ReviewedAt.ShouldBe(reviewedAt);
        body.ReviewedByUsername.ShouldBe("moderator");
    }

    [Fact(DisplayName = "Another user receives Forbidden.")]
    public async Task GetModelModerationStatus_OtherUser_ReturnsForbidden()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service
            .Setup(s => s.GetAsync(modelId, _callerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetModelModerationStatusResult.Forbidden());
        var controller = new GetModelModerationStatusController(_service.Object).WithUser(_callerId);

        // Act
        var result = await controller.GetModelModerationStatus(modelId, CancellationToken.None);

        // Assert
        var status = result.Result.ShouldBeOfType<StatusCodeResult>();
        status.StatusCode.ShouldBe(403);
    }

    [Fact(DisplayName = "A missing model returns NotFound.")]
    public async Task GetModelModerationStatus_MissingModel_ReturnsNotFound()
    {
        // Arrange
        var modelId = Guid.NewGuid();
        _service
            .Setup(s => s.GetAsync(modelId, _callerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetModelModerationStatusResult.NotFound());
        var controller = new GetModelModerationStatusController(_service.Object).WithUser(_callerId);

        // Act
        var result = await controller.GetModelModerationStatus(modelId, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundResult>();
    }

    [Fact(DisplayName = "A caller without a user id returns Unauthorized.")]
    public async Task GetModelModerationStatus_NoUser_ReturnsUnauthorized()
    {
        // Arrange
        var controller = new GetModelModerationStatusController(_service.Object).WithUser(null);

        // Act
        var result = await controller.GetModelModerationStatus(Guid.NewGuid(), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<UnauthorizedResult>();
        _service.Verify(
            s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
