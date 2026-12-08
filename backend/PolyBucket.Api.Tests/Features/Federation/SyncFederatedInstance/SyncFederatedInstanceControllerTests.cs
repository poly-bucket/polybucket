using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Domain;
using PolyBucket.Api.Features.Federation.SyncFederatedInstance.Http;
using PolyBucket.Api.Tests.Testing;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Federation.SyncFederatedInstance;

public class SyncFederatedInstanceControllerTests
{
    private readonly Mock<IFederationCatalogSyncService> _service = new();

    [Fact(DisplayName = "SyncFederatedInstance forwards instance ID and acting user ID to the sync service.")]
    public async Task SyncFederatedInstance_ValidCall_ReturnsServiceResult()
    {
        // Arrange
        var instanceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var expected = new SyncFederatedInstanceResponse
        {
            InstanceId = instanceId,
            DiscoveredCount = 3,
            ImportedCount = 1,
            LastSyncAt = DateTime.UtcNow
        };
        _service.Setup(s => s.SyncInstanceAsync(instanceId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OkObjectResult(expected));

        var controller = new SyncFederatedInstanceController(_service.Object).WithUser(userId);

        // Act
        var result = await controller.SyncFederatedInstance(instanceId);

        // Assert
        var ok = result.Result.ShouldBeOfType<OkObjectResult>();
        ok.Value.ShouldBe(expected);
    }

    [Fact(DisplayName = "SyncFederatedInstance forwards NotFound when peer instance does not exist.")]
    public async Task SyncFederatedInstance_MissingInstance_ReturnsNotFound()
    {
        // Arrange
        var instanceId = Guid.NewGuid();
        _service.Setup(s => s.SyncInstanceAsync(instanceId, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NotFoundObjectResult("not found"));

        var controller = new SyncFederatedInstanceController(_service.Object).WithUser(Guid.NewGuid());

        // Act
        var result = await controller.SyncFederatedInstance(instanceId);

        // Assert
        result.Result.ShouldBeOfType<NotFoundObjectResult>();
    }
}
