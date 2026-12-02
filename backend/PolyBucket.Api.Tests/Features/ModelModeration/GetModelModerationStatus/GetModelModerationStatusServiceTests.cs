using System;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using PolyBucket.Api.Features.ACL.Services;
using PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Domain;
using PolyBucket.Api.Features.ModelModeration.GetModelModerationStatus.Repository;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.ModelModeration.GetModelModerationStatus;

public class GetModelModerationStatusServiceTests
{
    private readonly Mock<IGetModelModerationStatusRepository> _repository = new();
    private readonly Mock<IPermissionService> _permissions = new();
    private readonly Guid _modelId = Guid.NewGuid();
    private readonly Guid _authorId = Guid.NewGuid();

    private GetModelModerationStatusService CreateService() =>
        new(_repository.Object, _permissions.Object);

    [Fact(DisplayName = "The author receives the review status.")]
    public async Task GetAsync_Author_ReturnsSuccess()
    {
        // Arrange
        _repository.Setup(r => r.GetAuthorIdAsync(_modelId, It.IsAny<CancellationToken>())).ReturnsAsync(_authorId);
        _repository.Setup(r => r.GetSnapshotAsync(_modelId, It.IsAny<CancellationToken>())).ReturnsAsync(
            new ModelModerationStatusSnapshot
            {
                Status = ModelModerationStatus.Pending,
                SubmittedAt = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc)
            });

        // Act
        var result = await CreateService().GetAsync(_modelId, _authorId, CancellationToken.None);

        // Assert
        result.Access.ShouldBe(GetModelModerationStatusAccess.Success);
        result.Status.ShouldBe(ModelModerationStatus.Pending);
        result.ReviewedByUsername.ShouldBeNull();
    }

    [Fact(DisplayName = "A moderator receives the reviewer name.")]
    public async Task GetAsync_Moderator_ReturnsReviewer()
    {
        // Arrange
        var moderatorId = Guid.NewGuid();
        _repository.Setup(r => r.GetAuthorIdAsync(_modelId, It.IsAny<CancellationToken>())).ReturnsAsync(_authorId);
        _permissions.Setup(p => p.IsAdminAsync(moderatorId)).ReturnsAsync(false);
        _permissions.Setup(p => p.GetUserRoleAsync(moderatorId)).ReturnsAsync(new Role { Name = "Moderator" });
        _repository.Setup(r => r.GetSnapshotAsync(_modelId, It.IsAny<CancellationToken>())).ReturnsAsync(
            new ModelModerationStatusSnapshot
            {
                Status = ModelModerationStatus.Approved,
                ReviewedAt = new DateTime(2026, 12, 2, 18, 0, 0, DateTimeKind.Utc),
                ReviewedByUsername = "ada"
            });

        // Act
        var result = await CreateService().GetAsync(_modelId, moderatorId, CancellationToken.None);

        // Assert
        result.Access.ShouldBe(GetModelModerationStatusAccess.Success);
        result.ReviewedByUsername.ShouldBe("ada");
    }

    [Fact(DisplayName = "Another user is forbidden.")]
    public async Task GetAsync_OtherUser_ReturnsForbidden()
    {
        // Arrange
        var otherId = Guid.NewGuid();
        _repository.Setup(r => r.GetAuthorIdAsync(_modelId, It.IsAny<CancellationToken>())).ReturnsAsync(_authorId);
        _permissions.Setup(p => p.IsAdminAsync(otherId)).ReturnsAsync(false);
        _permissions.Setup(p => p.GetUserRoleAsync(otherId)).ReturnsAsync(new Role { Name = "User" });

        // Act
        var result = await CreateService().GetAsync(_modelId, otherId, CancellationToken.None);

        // Assert
        result.Access.ShouldBe(GetModelModerationStatusAccess.Forbidden);
        _repository.Verify(r => r.GetSnapshotAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
